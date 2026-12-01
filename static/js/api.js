// Sunucu ile iletisim. API anahtarlari burada YOKTUR; butun yapay zeka istekleri sunucudan yapilir.

async function errorMessage(response) {
  try {
    const data = await response.json();
    if (typeof data.detail === "string") return data.detail;
    if (Array.isArray(data.detail)) return "Geçersiz istek: " + data.detail.map((d) => d.msg).join(", ");
  } catch {
    // JSON olmayan hata cevabi
  }
  return `Sunucu hatası (HTTP ${response.status})`;
}

export async function getJSON(url) {
  const response = await fetch(url);
  if (!response.ok) throw new Error(await errorMessage(response));
  return response.json();
}

export async function postJSON(url, body) {
  const response = await fetch(url, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  if (!response.ok) throw new Error(await errorMessage(response));
  return response.json();
}

// Sorguyu gonderir; sunucu her olayi ayri bir JSON satiri olarak akitir (NDJSON).
// Her satir geldigi anda onEvent cagrilir, boylece cevaplar beklemeden ekrana gelir.
export async function streamQuery(body, onEvent) {
  const response = await fetch("/api/query", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  if (!response.ok) throw new Error(await errorMessage(response));

  const reader = response.body.getReader();
  const decoder = new TextDecoder();
  let buffer = "";
  for (;;) {
    const { value, done } = await reader.read();
    if (done) break;
    buffer += decoder.decode(value, { stream: true });
    let newline;
    while ((newline = buffer.indexOf("\n")) >= 0) {
      const line = buffer.slice(0, newline).trim();
      buffer = buffer.slice(newline + 1);
      if (line) onEvent(JSON.parse(line));
    }
  }
  if (buffer.trim()) onEvent(JSON.parse(buffer));
}
