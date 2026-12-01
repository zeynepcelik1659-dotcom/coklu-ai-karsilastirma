// Kucuk ve guvenli bir Markdown donusturucu (harici kutuphane gerekmez).
// Once butun metin HTML'den kacirilir, sonra yalnizca bilinen bicimler etikete cevrilir.
// Bu sayede yapay zeka cevabindaki <script> gibi icerikler asla calismaz.

const escapeHtml = (s) =>
  s.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;").replace(/'/g, "&#39;");

function inline(text) {
  const codes = [];
  let s = text.replace(/`([^`]+)`/g, (_, code) => {
    codes.push(code);
    return `\u0000${codes.length - 1}\u0000`;
  });
  s = s
    .replace(/\*\*([^*]+)\*\*/g, "<strong>$1</strong>")
    .replace(/__([^_]+)__/g, "<strong>$1</strong>")
    .replace(/(^|[^*\w])\*([^*\n]+)\*(?!\*)/g, "$1<em>$2</em>")
    .replace(/\[([^\]]+)\]\((https?:\/\/[^\s)]+)\)/g,
      '<a href="$2" target="_blank" rel="noopener noreferrer">$1</a>');
  return s.replace(/\u0000(\d+)\u0000/g, (_, i) => `<code>${codes[Number(i)]}</code>`);
}

const RE = {
  fence: /^\s*```/,
  heading: /^(#{1,6})\s+(.*)$/,
  ul: /^\s*[-*+]\s+(.*)$/,
  ol: /^\s*\d+[.)]\s+(.*)$/,
  hr: /^\s*(-{3,}|\*{3,}|_{3,})\s*$/,
  quote: /^\s*&gt;\s?(.*)$/,
  tableRow: /^\s*\|.*\|\s*$/,
  tableSep: /^\s*\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)*\|?\s*$/,
};

const isBlockStart = (line) =>
  RE.fence.test(line) || RE.heading.test(line) || RE.ul.test(line) || RE.ol.test(line) ||
  RE.hr.test(line) || RE.quote.test(line) || RE.tableRow.test(line);

const cells = (row) => row.trim().replace(/^\|/, "").replace(/\|$/, "").split("|").map((c) => inline(c.trim()));

export function renderMarkdown(source) {
  const lines = escapeHtml(source || "").replace(/\r\n?/g, "\n").split("\n");
  let html = "";
  let i = 0;

  while (i < lines.length) {
    const line = lines[i];

    if (RE.fence.test(line)) {
      const code = [];
      i++;
      while (i < lines.length && !RE.fence.test(lines[i])) code.push(lines[i++]);
      i++;
      html += `<pre><code>${code.join("\n")}</code></pre>`;
      continue;
    }

    const heading = line.match(RE.heading);
    if (heading) {
      const level = Math.min(heading[1].length + 2, 6);
      html += `<h${level}>${inline(heading[2])}</h${level}>`;
      i++;
      continue;
    }

    if (RE.tableRow.test(line) && i + 1 < lines.length && RE.tableSep.test(lines[i + 1])) {
      const head = cells(line);
      i += 2;
      let body = "";
      while (i < lines.length && RE.tableRow.test(lines[i])) {
        body += "<tr>" + cells(lines[i++]).map((c) => `<td>${c}</td>`).join("") + "</tr>";
      }
      html += `<table><thead><tr>${head.map((c) => `<th>${c}</th>`).join("")}</tr></thead><tbody>${body}</tbody></table>`;
      continue;
    }

    if (RE.ul.test(line) || RE.ol.test(line)) {
      const ordered = RE.ol.test(line) && !RE.ul.test(line);
      const re = ordered ? RE.ol : RE.ul;
      const items = [];
      while (i < lines.length && re.test(lines[i])) {
        let item = lines[i++].match(re)[1];
        // Alt satira tasan madde metni
        while (i < lines.length && lines[i].trim() && /^\s{2,}/.test(lines[i]) && !isBlockStart(lines[i])) {
          item += " " + lines[i++].trim();
        }
        items.push(`<li>${inline(item)}</li>`);
      }
      html += ordered ? `<ol>${items.join("")}</ol>` : `<ul>${items.join("")}</ul>`;
      continue;
    }

    if (RE.hr.test(line)) {
      html += "<hr>";
      i++;
      continue;
    }

    if (RE.quote.test(line)) {
      const quote = [];
      while (i < lines.length && RE.quote.test(lines[i])) quote.push(inline(lines[i++].match(RE.quote)[1]));
      html += `<blockquote>${quote.join("<br>")}</blockquote>`;
      continue;
    }

    if (!line.trim()) {
      i++;
      continue;
    }

    const paragraph = [line];
    i++;
    while (i < lines.length && lines[i].trim() && !isBlockStart(lines[i])) paragraph.push(lines[i++]);
    html += `<p>${paragraph.map(inline).join("<br>")}</p>`;
  }
  return html;
}
