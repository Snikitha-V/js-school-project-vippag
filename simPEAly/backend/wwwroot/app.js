const statusEl = document.getElementById('status');
const tableBody = document.querySelector('#tags tbody');
const alarmsEl = document.getElementById('alarms');
const chartEl = document.getElementById('chart');
const dropEl = document.getElementById('drop');
const fileEl = document.getElementById('file');
const btnValidate = document.getElementById('validate');
const btnDocHtml = document.getElementById('docHtml');
const btnDocPdf = document.getElementById('docPdf');
const mtpResult = document.getElementById('mtpResult');

let latest = {};

// Chart setup
const chart = echarts.init(chartEl);
const seriesTemp = { name:'Temperature', type:'line', showSymbol:false, data:[] };
const seriesPress = { name:'Pressure', type:'line', showSymbol:false, data:[] };
chart.setOption({
  backgroundColor: 'transparent',
  textStyle: { color:'#cfe2ff' },
  tooltip: { trigger:'axis' },
  legend: { data:['Temperature','Pressure'] },
  xAxis: { type:'time' },
  yAxis: [{ type:'value' }],
  series: [seriesTemp, seriesPress]
});

function pushPoint(name, ts, value){
  const item = [ts, value];
  if(name==='Temperature'){ seriesTemp.data.push(item); if(seriesTemp.data.length>300) seriesTemp.data.shift(); }
  if(name==='Pressure'){ seriesPress.data.push(item); if(seriesPress.data.length>300) seriesPress.data.shift(); }
  chart.setOption({ series:[seriesTemp, seriesPress] });
}

// Tags table render
function renderTags(){
  tableBody.innerHTML = '';
  Object.entries(latest).forEach(([name, info])=>{
    const tr = document.createElement('tr');
    tr.innerHTML = `<td>${name}</td><td>${info.value}</td><td>${info.type}</td>`;
    tableBody.appendChild(tr);
  });
}

// Load initial tags
fetch('/api/tags').then(r=>r.json()).then(rows=>{
  rows.forEach(r=>{ latest[r.name||r.Name||r.name] = { value:r.lastValue??r.LastValue, type:r.dataType??r.DataType }; });
  renderTags();
});

// Alarms poll
async function refreshAlarms(){
  const rows = await fetch('/api/alarms').then(r=>r.json());
  alarmsEl.innerHTML = '';
  rows.forEach(a=>{
    const li = document.createElement('li');
    li.className = 'active';
    li.textContent = `${a.key||a.Key}: ${a.message||a.Message}`;
    alarmsEl.appendChild(li);
  });
}
setInterval(refreshAlarms, 1500);
refreshAlarms();

// SignalR live stream
const connection = new signalR.HubConnectionBuilder()
  .withUrl('/hubs/tags')
  .withAutomaticReconnect()
  .build();

connection.onreconnecting(()=> statusEl.textContent='reconnecting…');
connection.onreconnected(()=> statusEl.textContent='connected');
connection.onclose(()=> statusEl.textContent='disconnected');

async function start(){
  try{
    await connection.start();
    statusEl.textContent='connected';
    const stream = connection.stream('Stream');
    stream.subscribe({
      next: s => {
        const name = s.name || s.Name; const value = s.value ?? s.Value; const ts = new Date(s.timestampUtc || s.TimestampUtc);
        latest[name] = latest[name] || { type: typeof value };
        latest[name].value = value;
        renderTags();
        if(typeof value === 'number') pushPoint(name, ts, value);
      },
      complete: ()=> statusEl.textContent='complete',
      error: err => { console.error(err); statusEl.textContent='error'; }
    });
  }catch(e){ console.error(e); statusEl.textContent='error starting'; }
}
start();

// MTP Upload helpers
let mtpFile = null;
function setMtpFile(file){
  mtpFile = file;
  const enabled = !!mtpFile;
  btnValidate.disabled = !enabled;
  btnDocHtml.disabled = !enabled;
  btnDocPdf.disabled = !enabled;
}
fileEl.addEventListener('change', e=> setMtpFile(e.target.files[0] ?? null));
dropEl.addEventListener('dragover', e=>{ e.preventDefault(); dropEl.classList.add('hover'); });
dropEl.addEventListener('dragleave', ()=> dropEl.classList.remove('hover'));
dropEl.addEventListener('drop', e=>{ e.preventDefault(); dropEl.classList.remove('hover'); if(e.dataTransfer.files.length) setMtpFile(e.dataTransfer.files[0]); });

async function postForm(url){
  const fd = new FormData();
  fd.append('file', mtpFile);
  const res = await fetch(url, { method:'POST', body: fd });
  if(res.headers.get('content-type')?.includes('application/pdf')){
    const blob = await res.blob();
    const link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    link.download = 'mtp_report.pdf';
    link.click();
    return;
  }
  if(res.headers.get('content-type')?.includes('text/html')){
    const html = await res.text();
    const win = window.open('about:blank', '_blank');
    win.document.write(html);
    return;
  }
  const json = await res.json();
  mtpResult.textContent = JSON.stringify(json, null, 2);
}

btnValidate.addEventListener('click', ()=> postForm('/api/mtp/upload'));
btnDocHtml.addEventListener('click', ()=> postForm('/api/mtp/doc.html'));
btnDocPdf.addEventListener('click', ()=> postForm('/api/mtp/doc.pdf'));

window.addEventListener('resize', ()=> chart.resize());
