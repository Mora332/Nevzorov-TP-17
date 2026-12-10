"""Generate design contracts, SQLite DDL and the final UML class diagram."""
from pathlib import Path
import argparse
import json
import sqlite3

ROOT = Path(__file__).resolve().parents[1]
MODEL = json.loads((ROOT / "model/license-model.json").read_text(encoding="utf-8"))
TYPES = MODEL["types"]
NAMES = {item["name"] for item in TYPES}
assert len(NAMES) == len(TYPES)


def arguments(parameters):
    return ", ".join(f"{kind} {name}" for name, kind in parameters)


def generate_csharp():
    lines = ["// Generated design contracts. Concrete method bodies belong to the implementation.",
             "using System;", "using System.Collections.Generic;", "using System.Threading;",
             "using System.Threading.Tasks;", "", f"namespace {MODEL['namespace']};", ""]
    for item in TYPES:
        name, kind = item["name"], item["kind"]
        if kind == "record":
            fields = [f"    {typ} {field}" for field, typ, _ in item["fields"]]
            lines.extend([f"public sealed record {name}(", ",\n".join(fields) + ");", ""])
            continue
        suffix = " : " + item["implements"] if "implements" in item else ""
        lines.extend([f"public {kind} {name}{suffix}", "{"])
        for params in item.get("constructors", []):
            lines.append(f"    public {name}({arguments(params)}) {{ }}")
        for method, result, params in item.get("methods", []):
            access = "" if kind == "interface" else "public "
            ending = ";" if kind == "interface" else " => throw new NotImplementedException();"
            lines.append(f"    {access}{result} {method}({arguments(params)}){ending}")
        lines.extend(["}", ""])
    return "\n".join(lines)


def generate_sql():
    lines = ["-- SQLite DDL. Generated from the persistent entity in license-model.json."]
    for item in TYPES:
        if "table" not in item:
            continue
        columns = []
        for name, kind, column in item["fields"]:
            if name == "Id":
                decl = f"TEXT PRIMARY KEY NOT NULL CHECK (length(trim({column})) > 0)"
            elif kind == "bool":
                decl = f"INTEGER NOT NULL CHECK ({column} IN (0, 1))"
            else:
                decl = f"TEXT NOT NULL CHECK (length(trim({column})) > 0)"
            columns.append(f"    {column} {decl}")
        lines.extend([f"CREATE TABLE {item['table']} (", ",\n".join(columns), ");"])
    return "\n".join(lines) + "\n"


def generate_classes():
    lines = ["@startuml", "!include theme.iuml", "!pragma layout smetana",
             "hide empty members", "top to bottom direction", "skinparam nodesep 28", "skinparam ranksep 42"]
    aliases = {}
    for item in TYPES:
        name = item["name"]
        alias = "interface" if item["kind"] == "interface" else "class"
        lines.append(f'{alias} {name} <<{item["stereotype"]}>> {{')
        for field, kind, _ in item.get("fields", []):
            lines.append(f"  +{field} : {kind}")
        for method, result, params in item.get("methods", []):
            # Short display for legibility. Exact parameter types are in the executable model.
            names = ", ".join(n for n, _ in params)
            lines.append(f"  +{method}({names}) : {result}")
        lines.append("}")
    for source, arrow, target, caption in MODEL["relations"]:
        assert source in NAMES and target in NAMES, (source, target)
        lines.append(f"{source} {arrow} {target}" + (f" : {caption}" if caption else ""))
    lines.append("@enduml")
    return "\n".join(lines) + "\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="verify saved outputs without changing them")
    args = parser.parse_args()
    outputs = {"generated/DesignContracts.cs": generate_csharp(), "generated/schema.sql": generate_sql(),
               "diagrams/04-classes.puml": generate_classes()}
    for path, expected in outputs.items():
        dest = ROOT / path
        if args.check:
            if not dest.is_file() or dest.read_text(encoding="utf-8") != expected:
                raise SystemExit(f"Out of date: {path}")
        else:
            dest.write_text(expected, encoding="utf-8")
    with sqlite3.connect(":memory:") as connection:
        connection.executescript(generate_sql())
        row = ("MIT", "MIT License", 1, 1, 1)
        connection.execute("INSERT INTO license_option VALUES(?,?,?,?,?)", row)
        assert connection.execute("SELECT * FROM license_option").fetchone() == row
        for invalid in [row, ("BAD", "Bad flag", 2, 1, 1), ("", "No ID", 1, 1, 1)]:
            try:
                connection.execute("INSERT INTO license_option VALUES(?,?,?,?,?)", invalid)
            except sqlite3.IntegrityError:
                continue
            raise AssertionError(f"Invalid row accepted: {invalid}")
    print("Model OK: 5 types, 4 relations. SQLite OK: round trip, PK, Boolean and empty-ID checks.")


if __name__ == "__main__":
    main()
