'use strict';
const modal=$('modal'), inside=$('inside'), problem=$('problem');
let requestId=0, saving=false, toastTimer;
$('close').onclick=()=>modal.close();
modal.oncancel=e=>{if(saving)e.preventDefault()};
$('add').onclick=()=>edit(tab);
function show(title){
  $('modalTitle').textContent=title;
  inside.replaceChildren(); problem.textContent='';
  if(!modal.open)modal.showModal();
  modal.scrollTop=0;
  return ++requestId;
}
function busy(value){
  saving=value; $('close').disabled=value;
  inside.querySelectorAll('button').forEach(b=>b.disabled=value);
}
function report(error){
  problem.textContent=[error.message,...Object.values(error.errors||{}).flat(),
    error.ref?'ID zgłoszenia '+error.ref:''].filter(Boolean).join('\n');
  problem.scrollIntoView({block:'nearest'});
}
function done(message){
  modal.close(); $('toast').textContent=message; $('toast').hidden=false;
  clearTimeout(toastTimer);toastTimer=setTimeout(()=>$('toast').hidden=true,3500);
  render();
}
function linkButton(text,action){
  const b=button(text,action); b.className='link';return b;
}
function removeButton(kind,row){
  const b=button('Usuń',()=>confirmDelete(kind,row)); b.className='danger';return b;
}
function confirmDelete(kind,row){
  show('Usunąć '+(kind==='clients'?'klienta':'umowę')+'?');
  inside.append(node('p',row.name+' · Operacja jest nieodwracalna.'));
  const bar=node('div',null,'bar');
  const yes=button('Usuń',async()=>{
    busy(true);
    try{
      await api(kind+'/'+row.id,null,'DELETE');
      done('Usunięto rekord.');
    }catch(error){report(error)}finally{busy(false)}
  });
  yes.className='danger';
  bar.append(button('Anuluj',()=>modal.close()),yes); inside.append(bar);
  bar.firstChild.focus();
}
const clientFields=[
 ['name','Nazwa klienta','text',200],['nip','NIP','text',10],
 ['city','Miasto','text',100],['email','E-mail','email',254],['phone','Telefon','tel',20]
];
const contractFields=[
 ['name','Numer umowy','text',50],['clientId','Klient','select'],
 ['assetName','Przedmiot leasingu','text',200],['netValue','Wartość netto (PLN)','number'],
 ['initialPaymentPercent','Opłata wstępna (%)','number'],['residualValuePercent','Wykup (%)','number'],
 ['startDate','Początek umowy','date'],['endDate','Koniec umowy','date'],
 ['status','Status','select'],['description','Opis (opcjonalny)','textarea',1000]
];
async function clientOptions(){
  const result=[];
  for(let n=1;;n++){
    const data=await api('clients?sortBy=name&pageSize=100&page='+n);
    result.push(...data.items);
    if(!data.hasNextPage)return result;
  }
}
function makeRequest(form,record){
  const body=Object.fromEntries(new FormData(form));
  for(const key of ['clientId','netValue','initialPaymentPercent','residualValuePercent']){
    if(key in body)body[key]=Number(body[key]);
  }
  if(record.id)body.rowVersion=record.rowVersion;
  return body;
}
async function edit(kind,id){
  const client=kind==='clients';
  const seq=show(client?(id?'Edytuj klienta':'Nowy klient'):(id?'Edytuj umowę':'Nowa umowa'));
  inside.textContent='Wczytywanie formularza…';
  try{
    const [row,options]=await Promise.all([id?api(kind+'/'+id):{},client?[]:clientOptions()]);
    if(!modal.open||seq!==requestId)return;
    inside.replaceChildren();
    if(!client&&!options.length){inside.textContent='Najpierw dodaj klienta w zakładce Klienci.';return}
    const form=node('form',null,'fields');
    for(const [key,title,type,max] of client?clientFields:contractFields){
      const label=node('label',title);
      const el=node(type==='select'||type==='textarea'?type:'input');
      if(el.tagName==='INPUT')el.type=type;
      el.name=key; el.required=key!=='description';
      if(max)el.maxLength=max;
      if(type==='number'){
        el.step='0.01'; el.min=key==='netValue'?'0.01':'0';
        if(key!=='netValue')el.max='100';
      }
      if(key==='nip'){el.pattern='[0-9]{10}';el.inputMode='numeric'}
      if(key==='status')for(const [v,t] of Object.entries(labels))el.add(new Option(t,v));
      if(key==='clientId'){
        el.add(new Option('Wybierz klienta',''));
        for(const c of options)el.add(new Option(c.name+' · '+c.nip,c.id));
      }
      el.value=row[key]??(key==='status'?'Draft':key.endsWith('Percent')?'0':'');
      label.append(el);form.append(label);
    }
    if(!client)attachPreview(form);
    const bar=node('div',null,'bar'),submit=node('button','Zapisz');
    bar.append(button('Anuluj',()=>modal.close()),submit);form.append(bar);inside.append(form);
    form.onsubmit=async e=>{
      e.preventDefault(); if(saving)return;
      problem.textContent='';busy(true);submit.textContent='Zapisywanie…';
      try{
        const data=makeRequest(form,row);
        await api(kind+(id?'/'+id:''),data,id?'PUT':'POST');
        done(id?'Zapisano zmiany.':'Dodano rekord.');
      }catch(error){report(error)}
      finally{busy(false);submit.textContent='Zapisz'}
    };
    form.elements[0].focus();
  }catch(error){inside.replaceChildren();report(error)}
}
async function details(kind,id){
  const client=kind==='clients', seq=show(client?'Karta klienta':'Szczegóły umowy');
  inside.textContent='Pobieranie danych…';
  try{
    const [row,contracts]=await Promise.all([api(kind+'/'+id),client?api('clients/'+id+'/contracts'):[]]);
    if(seq!==requestId||!modal.open)return;
    inside.replaceChildren(node('h3',row.name));
    const grid=node('dl');
    function pair(title,value){grid.append(node('dt',title),node('dd',value??'—'))}
    for(const [key,title,type] of (client?clientFields:contractFields).slice(1)){
      let v=row[key];
      if(key==='clientId')v=row.clientName;
      if(key==='status')v=labels[v];
      if(type==='date')v=v.split('-').reverse().join('.');
      if(key==='netValue')v=currency.format(v);
      if(key.endsWith('Percent'))v+=' %';
      pair(title,v);
    }
    inside.append(grid);
    if(client){
      pair('Wartość umów netto',currency.format(row.totalContractsValue));
      inside.append(node('h3','Umowy klienta ('+contracts.length+')'));
      for(const c of contracts)inside.append(linkButton(c.name+' · '+currency.format(c.netValue),()=>details('contracts',c.id)));
    }else{
      pair('Opłata wstępna',currency.format(row.initialPaymentAmount));
      pair('Finansowanie',currency.format(row.financingAmount));
      pair('Wykup',currency.format(row.residualValueAmount));
      pair('Autor',row.createdBy);
    }
    const bar=node('div',null,'bar');
    if(role==='Admin')bar.append(removeButton(kind,row));
    bar.append(button('Edytuj',()=>edit(kind,id)));inside.append(bar);
  }catch(error){inside.replaceChildren();report(error)}
}
function chart(groups){
  const box=node('section',null,'panel breakdown'),canvas=node('canvas');
  canvas.width=canvas.height=420;canvas.setAttribute('aria-hidden','true');
  const ctx=canvas.getContext('2d'),total=groups.reduce((a,g)=>a+g.totalCount,0);
  box.append(node('h2','Statusy umów'),canvas);
  let angle=-Math.PI/2;
  const keys=['Active','Signed','Draft','Completed'];
  groups.forEach(({totalCount:n},i)=>{
    const end=angle+2*Math.PI*n/(total||1);
    ctx.beginPath();ctx.arc(210,210,177,angle,end);
    ctx.lineWidth=44;ctx.strokeStyle=['#008675','#4279ca','#eba42d','#94a4b9'][i];ctx.stroke();angle=end;
    const line=node('div',null,'legend');
    line.append(node('span',labels[keys[i]]),node('strong',n));box.append(line);
  });
  ctx.fillStyle='#10243e';ctx.font='bold 80px sans-serif';ctx.textAlign='center';ctx.textBaseline='middle';ctx.fillText(total,210,210);
  return box;
}

// Obliczenia w groszach i setnych częściach procenta.
function previewAmounts(net,initial,residual){
  const cents=Math.round(net*100);
  const portion=percent=>Number((BigInt(cents)*BigInt(Math.round(percent*100))+5000n)/10000n);
  const upfront=portion(initial);
  return [upfront,cents-upfront,portion(residual)];
}
function attachPreview(form){
  const fields=['netValue','initialPaymentPercent','residualValuePercent'].map(k=>form.elements[k]);
  const box=node('section',null,'estimate');
  form.append(box);
  function refresh(){
    box.replaceChildren();
    const [net,initial,residual]=fields.map(el=>el.valueAsNumber);
    if(!fields.every(el=>el.validity.valid) || !Number.isSafeInteger(Math.round(net*100))){
      box.textContent='Wpisz poprawne parametry, aby zobaczyć kwoty.';return;
    }
    if(Math.round(initial*100)+Math.round(residual*100)>10000){
      box.textContent='Opłata wstępna i wykup przekraczają łącznie 100%.';return;
    }
    previewAmounts(net,initial,residual).forEach((value,i)=>{
      const part=node('div',['Opłata wstępna','Finansowanie','Wykup'][i]);
      part.append(node('strong',currency.format(value/100)));box.append(part);
    });
  }
  for(const field of fields)field.addEventListener('input',refresh);
  refresh();
}
