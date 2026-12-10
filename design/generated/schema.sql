-- SQLite DDL. Generated from the persistent entity in license-model.json.
CREATE TABLE license_option (
    id TEXT PRIMARY KEY NOT NULL CHECK (length(trim(id)) > 0),
    name TEXT NOT NULL CHECK (length(trim(name)) > 0),
    allows_commercial INTEGER NOT NULL CHECK (allows_commercial IN (0, 1)),
    allows_modification INTEGER NOT NULL CHECK (allows_modification IN (0, 1)),
    allows_closed_source INTEGER NOT NULL CHECK (allows_closed_source IN (0, 1))
);
