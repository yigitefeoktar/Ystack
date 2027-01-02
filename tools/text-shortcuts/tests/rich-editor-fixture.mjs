import http from 'node:http';

let latest;
const html = `<!doctype html><html><head><meta charset="utf-8"><title>Text Shortcuts selection fixture</title>
<style>body{font:16px system-ui;margin:40px}#composer{padding:20px;border:1px solid gray;min-height:100px}</style>
</head><body><h1>Synthetic rich editor</h1>
<div id="composer" contenteditable="true" role="textbox" aria-label="Synthetic prompt editor" aria-multiline="true"><p>first synthetic paragraph</p><p>second synthetic paragraph</p></div>
<script>
const editor = document.getElementById('composer');
editor.focus();
getSelection().collapse(editor.firstElementChild.firstChild, 0);
// Model-driven editors can keep a separate selection for their paste handler.
// Accessibility range selection alone does not notify these keyboard handlers.
let modelRange = getSelection().getRangeAt(0).cloneRange();
function syncModel() { modelRange = getSelection().getRangeAt(0).cloneRange(); record(); }
editor.addEventListener('keyup', syncModel);
editor.addEventListener('mouseup', syncModel);
editor.addEventListener('paste', event => {
  event.preventDefault();
  const selection = getSelection();
  selection.removeAllRanges();
  selection.addRange(modelRange);
  document.execCommand('insertText', false, event.clipboardData.getData('text/plain'));
  syncModel();
});
function record() {
  fetch('/state', { method: 'POST', body: JSON.stringify({ text: editor.innerText, selected: getSelection().toString(), focused: document.activeElement === editor }) });
}
document.addEventListener('selectionchange', record);
editor.addEventListener('input', record);
record();
</script></body></html>`;
const server = http.createServer(async (request, response) => {
  if (request.url === '/state' && request.method === 'POST') {
    let body = '';
    for await (const chunk of request) body += chunk;
    latest = JSON.parse(body);
    response.end('ok');
  } else if (request.url === '/state') {
    response.setHeader('Content-Type', 'application/json');
    response.end(JSON.stringify(latest));
  } else {
    response.setHeader('Content-Type', 'text/html; charset=utf-8');
    response.end(html);
  }
});
server.listen(0, '127.0.0.1', () => console.log('PORT ' + server.address().port));
