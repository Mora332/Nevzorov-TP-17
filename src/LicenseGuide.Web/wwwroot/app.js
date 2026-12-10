const byId = id => document.getElementById(id);
const list = byId("results");
let selected;
let requestNumber = 0;
let mode = "";

async function getMode() {
  const response = await fetch("/api/source");
  if (!response.ok) throw new Error("source");
  mode = (await response.json()).mode;
  byId("source-mode").textContent = mode === "demo"
    ? "Демонстрационный режим · локальные тексты" : "Источник текстов · FTP";
}
getMode().catch(() => { byId("source-mode").textContent = "Источник текстов недоступен"; });

byId("criteria").addEventListener("submit", async event => {
  event.preventDefault();
  const sequence = ++requestNumber;
  byId("selection").hidden = false;
  byId("detail").hidden = true;
  byId("status").textContent = "Идёт подбор…";
  list.replaceChildren();
  const query = new URLSearchParams();
  for (const id of ["commercial", "modify", "closedSource"]) query.set(id, byId(id).checked);
  try {
    const response = await fetch("/api/licenses?" + query);
    if (!response.ok) throw new Error("find");
    const matches = await response.json();
    if (sequence !== requestNumber) return;
    for (const option of matches) {
      const item = document.createElement("li");
      const title = document.createElement("strong");
      const code = document.createElement("span");
      const button = document.createElement("button");
      title.textContent = option.name;
      code.textContent = " (" + option.id + ")";
      title.append(code);
      button.type = "button";
      button.textContent = "Открыть текст";
      button.setAttribute("aria-label", "Открыть текст " + option.id);
      button.addEventListener("click", () => showLicense(option));
      item.dataset.license = option.id;
      item.append(title, " ", button);
      list.append(item);
    }
    byId("status").textContent = matches.length ? "Найдено лицензий: " + matches.length : "Подходящих лицензий нет.";
    byId("output-title").focus();
  } catch {
    if (sequence === requestNumber) byId("status").textContent = "Не удалось выполнить подбор. Попробуйте ещё раз.";
  }
});

async function showLicense(option) {
  const sequence = ++requestNumber;
  selected = option;
  byId("selection").hidden = true;
  byId("detail").hidden = false;
  byId("license-heading").textContent = option.name;
  byId("license-heading").focus();
  byId("license-text").hidden = true;
  byId("license-text").textContent = "";
  byId("issue").hidden = true;
  byId("retry").hidden = true;
  byId("origin").textContent = "Загрузка текста…";
  try {
    const response = await fetch("/api/licenses/" + encodeURIComponent(option.id) + "/text");
    if (!response.ok) throw new Error("text");
    const content = await response.text();
    if (sequence !== requestNumber) return;
    byId("origin").textContent = mode === "demo" ? "Локальная копия · демонстрационный режим" : "Текст загружен с FTP-сервера";
    byId("license-text").textContent = content;
    byId("license-text").hidden = false;
  } catch {
    if (sequence !== requestNumber) return;
    byId("origin").textContent = option.id;
    byId("issue").textContent = "Источник текста недоступен. Попробуйте повторить загрузку.";
    byId("issue").hidden = false;
    byId("retry").hidden = false;
  }
}
byId("retry").addEventListener("click", () => showLicense(selected));
byId("back").addEventListener("click", () => {
  ++requestNumber;
  byId("detail").hidden = true;
  byId("selection").hidden = false;
  const button = list.querySelector('[data-license="' + selected.id + '"] button');
  if (button) button.focus();
});
