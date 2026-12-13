'use strict';
const $ = id => document.getElementById(id);
const login = $('login'), filters = $('filters'), content = $('content');
const labels = {Draft:'W przygotowaniu',Signed:'Podpisana',Active:'Aktywna',Completed:'Zakończona'};
const currency = new Intl.NumberFormat('pl-PL',{style:'currency',currency:'PLN'});
const columns = {
  contracts:{name:'Numer',clientName:'Klient',assetName:'Przedmiot',netValue:'Wartość netto',status:'Status'},
  clients:{name:'Nazwa klienta',nip:'NIP',city:'Miasto',contractsCount:'Umowy',totalContractsValue:'Wartość umów'}
};
let role='', token='', tab, page, order, sort, params, generation=0;
function node(tag,text,cls){
  const el=document.createElement(tag);
  if(text!=null) el.textContent=text;
  if(cls) el.className=cls;
  return el;
}
function button(text,action,disabled=false){
  const el=node('button',text,'light');
  el.type='button'; el.onclick=action; el.disabled=disabled;
  return el;
}
function logout(message=''){
  clearTimeout(expirationTimer);
  try{sessionStorage.removeItem('lease.session')}catch{}
  $('modal').close(); $('toast').hidden=true; role=''; generation++; token=''; content.replaceChildren(); filters.reset();
  $('account').textContent=''; $('app').hidden=true; $('gate').hidden=false;
  login.reset(); $('warning').textContent=message;
}
$('logout').onclick=()=>logout();
async function api(path,payload,method=payload?'POST':'GET'){
  const headers={Accept:'application/json'};
  const options={method,headers,cache:'no-store'};
  const current=token;
  if(payload){
    headers['Content-Type']='application/json';
    options.body=JSON.stringify(payload);
  }
  if(path!=='auth/login') headers.Authorization='Bearer '+current;
  const response=await fetch('/api/'+path,options);
  const data=await response.json().catch(()=>null);
  if(!response.ok){
    if(response.status===401 && path!=='auth/login' && token===current) logout('Sesja wygasła. Zaloguj się ponownie.');
    throw Object.assign(Error(data?.detail || 'Błąd HTTP '+response.status),
      {errors:data?.errors, status:response.status, ref:data?.correlationId});
  }
  if(response.status===204)return;
  if(!data) throw Error('API zwróciło nieprawidłową odpowiedź.');
  return data;
}
login.onsubmit=async e=>{
  e.preventDefault();
  const submit=login.querySelector('button');
  submit.disabled=true; $('warning').textContent='Logowanie…';
  try{
    const auth=await api('auth/login',Object.fromEntries(new FormData(login)));
    await startSession(auth);
  }catch(error){token='';$('warning').textContent=error.message}
  finally{submit.disabled=false}
};
function openTab(next){
  $('add').hidden=next==='home'; $('add').textContent=next==='clients'?'+ Dodaj klienta':'+ Dodaj umowę';
  tab=next; page=1; sort='name'; order='asc'; params={};
  filters.reset(); filters.hidden=tab==='home';
  for(const field of ['status','city','minValue','maxValue']){
    const el=filters.elements[field];
    el.hidden=el.disabled=tab!==(field==='city'?'clients':'contracts');
  }
  for(const b of document.querySelectorAll('nav button')){
    const active=b.dataset.tab===tab;
    b.classList.toggle('active',active);
    if(active) $('heading').textContent=b.textContent;
  }
  render();
}
for(const b of document.querySelectorAll('nav button')) b.onclick=()=>openTab(b.dataset.tab);
filters.onsubmit=e=>{
  e.preventDefault(); page=1; params=Object.fromEntries([...new FormData(filters)].filter(([,v])=>v!==''));render();
};
$('clear').onclick=()=>openTab(tab);
function table(data,kind,sortable){
  const grid=node('table'), head=grid.createTHead().insertRow(), body=grid.createTBody();
  for(const [key,title] of Object.entries(columns[kind])){
    const th=node('th');
    if(sortable){
      const b=button(title+(sort===key?(order==='asc'?' ↑':' ↓'):''),()=>{
        order=sort===key && order==='asc'?'desc':'asc'; sort=key; page=1; render();
      });
      b.className=''; th.append(b);
    }else th.textContent=title;
    head.append(th);
  }
  if(sortable)head.append(node('th','Akcje'));
  for(const row of data.items){
    const tr=body.insertRow();
    for(const key of Object.keys(columns[kind])){
      const cell=tr.insertCell(), value=row[key];
      if(key==='name')cell.append(linkButton(value,()=>details(kind,row.id)));
      else if(key==='status') cell.append(node('em',labels[value]||value,value));
      else cell.textContent=key.endsWith('Value')?currency.format(value):value;
    }
    if(sortable){
      const actions=tr.insertCell();
      actions.append(button('Edytuj',()=>edit(kind,row.id)));
      if(role==='Admin')actions.append(removeButton(kind,row));
    }
  }
  return grid;
}
async function render(){
  const id=++generation;
  content.replaceChildren(); $('notice').textContent='Ładowanie danych…';
  try{
    const panel=node('section',null,'panel');
    if(tab==='home'){
      const [clients,contracts,summary]=await Promise.all([
        api('clients?pageSize=1'),api('contracts?pageSize=5&sortBy=createdAt&sortOrder=desc'),
        portfolio(id)
      ]);
      if(id!==generation)return;
      const cards=node('div',null,'cards');
      for(const [name,data] of [['Klienci',clients],['Umowy',{totalCount:summary.count}],['Aktywne',summary.groups[0]],['Finansowanie · wszystkie umowy',{totalCount:currency.format(summary.cents/100)}]]){
        const card=node('article',name);card.append(node('b',data.totalCount)); cards.append(card);
      }
      const strip=node('div',null,'strip');
      strip.append(node('h2','Ostatnie umowy'),button('Wszystkie →',()=>openTab('contracts')));
      panel.append(strip,table(contracts,'contracts',false)); content.append(cards);
      const split=node('div',null,'split');
      split.append(chart(summary.groups),panel);
      content.append(split); $('notice').textContent=''; return;
    }else{
      const data=await api(tab+'?'+new URLSearchParams({...params,page,sortBy:sort,sortOrder:order}));
      if(id!==generation)return;
      if(!data.items.length && page>1){page=Math.max(1,data.totalPages);return render()}
      if(data.items.length){
        panel.append(table(data,tab,true));
        const pager=node('div',null,'pager');
        const start=(page-1)*data.pageSize+1;
        pager.append(node('span',start+'–'+(start+data.items.length-1)+' z '+data.totalCount));
        const numbers=node('div',null,'numbers');
        const go=n=>{page=n;render()};
        numbers.append(button('←',()=>go(page-1),!data.hasPreviousPage));
        for(const n of pageLinks(page,data.totalPages)){
          if(n===null){numbers.append(node('span','…'));continue}
          const b=button(n,()=>go(n));
          if(n===page)b.setAttribute('aria-current','page');
          numbers.append(b);
        }
        numbers.append(button('→',()=>go(page+1),!data.hasNextPage));
        pager.append(numbers);
        panel.append(pager);
      }else panel.append(node('div','Brak wyników. Zmień filtry.','strip'));
    }
    $('notice').textContent='';content.append(panel);
  }catch(error){
    if(id===generation){$('notice').textContent=error.message;content.append(button('Spróbuj ponownie',render))}
  }
}

// Sesja jest dostępna tylko w bieżącej karcie.
let expirationTimer;
async function startSession({accessToken,expiresAt}){
  const remaining=Date.parse(expiresAt)-Date.now();
  if(!accessToken || !Number.isFinite(remaining) || remaining<=0)
    throw Error('Sesja wygasła. Zaloguj się ponownie.');
  token=accessToken;
  const profile=await api('profile');
  if(token!==accessToken)return;
  role=profile.role;
  try{sessionStorage.setItem('lease.session',JSON.stringify({accessToken,expiresAt}))}catch{}
  clearTimeout(expirationTimer);
  expirationTimer=setTimeout(()=>logout('Sesja wygasła. Zaloguj się ponownie.'),Math.max(0,Date.parse(expiresAt)-Date.now()));
  $('account').textContent=profile.username+' · '+role;
  $('gate').hidden=true; $('app').hidden=false; login.reset(); openTab('home');
}
window.addEventListener('DOMContentLoaded',async()=>{
  const submit=login.querySelector('button');
  try{
    const saved=sessionStorage.getItem('lease.session');
    if(!saved)return;
    submit.disabled=true;
    $('warning').textContent='Sprawdzanie sesji…';
    await startSession(JSON.parse(saved));
  }catch(e){logout('Zaloguj się ponownie.')}
  finally{submit.disabled=false}
});

function pageLinks(current,last){
  const result=[];
  for(let n=1;n<=last;n++){
    if(last<=7 || n===1 || n===last || Math.abs(n-current)<=1)result.push(n);
    else if(result.at(-1)!==null)result.push(null);
  }
  return result;
}

// Sumujemy kwoty wyliczone przez API we wszystkich statusach.
async function portfolio(id){
  const keys=['Active','Signed','Draft','Completed'];
  const groups=keys.map(()=>({totalCount:0}));
  let cents=0,count=0;
  for(let n=1;;n++){
    const data=await api('contracts?sortBy=id&sortOrder=asc&pageSize=100&page='+n);
    if(id!==generation)return;
    for(const row of data.items){
      cents+=Math.round(row.financingAmount*100);
      groups[keys.indexOf(row.status)].totalCount++;
      count++;
    }
    if(!data.hasNextPage)return {groups,cents,count};
  }
}
