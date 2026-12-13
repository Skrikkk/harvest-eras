// 261213 AMD#3. Run with node docs/check.cjs. No dependencies or saved games.
const fs=require('node:fs'), vm=require('node:vm'), assert=require('node:assert/strict');
const path=require('node:path');
const read=file=>fs.readFileSync(path.join(__dirname,file),'utf8');
const write=(file,data)=>fs.writeFileSync(path.join(__dirname,file),data);
// Exercise the shipped state transitions with a virtual clock and no persistent storage.
let now=10000;
const stub={addEventListener(){},classList:{toggle(){}}};
const context=vm.createContext({Date:{now:()=>now},setInterval(){},window:stub,
  document:{getElementById:()=>stub,querySelector:()=>stub},localStorage:{getItem(){},setItem(){}}});
vm.runInContext(read('../farm.js'),context);
const run=s=>vm.runInContext(s,context);
const act=(...names)=>names.forEach(name=>{now+=200;run('act("'+name+'")')});
for(const [father,bags,seconds] of [['hill',2,4],['river',4,6]]){
  run('s=fresh()');
  act('work','work','work','tools','sow');now+=8000;
  act('harvest','scan','move','switch','work','work','work','work','sample','work','work','jump','maintain');
  assert.equal(run('s.phase'),5);
  run('s.father="'+father+'"');act('three');
  assert.equal(run('s.f1'),bags);
  const original=run('JSON.stringify(s)');
  act('work','work','work','two');
  assert.equal(run('s.phase'),6);
  assert.equal(run('!!s.sold'),false);
  run('s='+original);act('plantHybrid');
  assert.equal(run('s.ancientCrop.readyAt')-now,seconds*1000);
  now+=seconds*1000;act('sellHybrid','two');
  assert.equal(run('s.cash'),1);
  assert.equal(run('!!s.early'),father==='hill');
  assert.equal(run('!!s.store'),father==='river');
  const start=run('JSON.stringify(s)');
  for(const route of ['move','wait','stock']){
    run('s='+start);
    if(route==='stock') act('increase','increase');
    if(route==='wait') act('season'); else run('s.region="shore"');
    act('cross','cross');
    assert.equal(run('s.twoSeeds'),4);
    assert.equal(run('s.light'),route==='stock'?2:0);
    if(route==='stock'){
      act('season','cross');
      assert.equal(run('s.twoSeeds'),8);assert.equal(run('s.light'),1);
    }
    act('bulk');
    if(route!=='stock'){
      assert.equal(run('s.phase'),6);
      act('finish');
    }
    assert.equal(run('s.phase'),7);
    assert.equal(run('s.delivered'),route==='stock'?8:4);
    assert.equal(run('s.twoSeeds'),0);
  }
}
console.log('Passed both lines, work shortcut and all three routes.');

// Old lots lack batch IDs. Never pool their stock for a new order.
run("s={...fresh(),phase:5,f1:2,lots:['hill','hill'],a:1}");
act('three','plantHybrid'); now+=6000; act('sellHybrid');
assert.equal(run('!!s.store'),false);
run('s={...fresh(),phase:6,cycle:2,light:2,twoSeeds:8}');act('bulk');
assert.equal(run('s.phase'),6);
act('finish');assert.equal(run('s.twoSeeds'),4);
run("s={...fresh(),phase:5,a:2}");
act("three");run('s.father="hill"');act("three","plant-4");
assert.equal(run("s.ancientCrop.variety"),"hill");
assert.equal(run("s.ancientCrop.batch"),2);
now+=4000;act("sellHybrid","plant-0");now+=6000;act("sellHybrid");
assert(run("s.early && s.store && s.f1===4"));
const rows=['春凉谷,春暖岸,夏凉谷,夏暖岸,春末母本,春末杂交种,夏末母本,夏末杂交种,未执行田块,丰仓达标'];
let count=0;
for(let mask=0;mask<16;mask++){
  run('s={...fresh(),phase:6,light:1,twoSeeds:0}');
  const p=run('projectRice('+mask+')');
  for(const f of p.fields){
    if(f.bit===4)act('season');
    if(f.selected)act('field-'+f.id,f.cool?'increase':'cross');
    assert.equal(run('s.region')===f.id||!f.selected,true);
    if(f.bit===2||f.bit===8){
      assert.equal(run('s.light'),p.totals[f.season].light);
      assert.equal(run('s.twoSeeds'),p.totals[f.season].seeds);
    }
  }
  act('bulk');assert.equal(run('s.phase===7'),p.bulk);
  count+=Number(p.bulk);
  rows.push([...p.fields.map(f=>!f.selected?'闲置':f.missing?'缺母本':f.cool?'繁殖':'制种'),
    p.totals[0].light,p.totals[0].seeds,p.light,p.seeds,p.blocked,p.bulk?'是':'否'].join(','));
}
assert.equal(count,3);
write('rice.csv','\ufeff'+rows.join('\n')+'\n');
console.log('16 spring/summer plans verified against gameplay. Three qualify.');

const plans=[[2,'春季交付','#985433'],[7,'春夏各制一批','#23634a'],[13,'夏季集中制种','#395b94']];
const graph=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 810 280" width="810" height="280" font-family="Microsoft YaHei,sans-serif" font-size="15" fill="#243d32"><rect width="810" height="280" rx="14" fill="#faf7eb"/>'];
for(const [j,title] of ['母本库存（批）','杂交种库存（袋）'].entries()){
  const x=65+j*390, max=j?8:3;
  graph.push('<text x="'+x+'" y="30" font-weight="bold">'+title+'</text>');
  for(let v=0;v<=max;v+=j?4:1){
    const y=186-v*126/max;
    graph.push('<path d="M'+x+' '+y+'h290" stroke="#d9d8cc"/><text x="'+(x-26)+'" y="'+(y+5)+'">'+v+'</text>');
  }
  for(const [i,t] of ['春初','春末','夏末'].entries())graph.push('<text text-anchor="middle" x="'+(x+i*145)+'" y="211">'+t+'</text>');
  plans.forEach(([mask,name,color],n)=>{
    const p=run('projectRice('+mask+')');
    const values=[j?0:1,...p.totals.map(t=>j?t.seeds:t.light)];
    const pts=values.slice(0,n===0?2:3).map((v,i)=>(x+i*145)+','+(186-v*126/max));
    graph.push('<polyline points="'+pts.join(' ')+'" stroke="'+color+'" fill="none" stroke-width="3" stroke-dasharray="'+(n===2?'6 5':'none')+'"/>');
    for(const pt of pts){
      const [cx,cy]=pt.split(',');
      graph.push('<circle cx="'+cx+'" cy="'+cy+'" r="'+(7-n*2)+'" fill="'+color+'"/>');
    }
    if(!j)graph.push('<text x="'+(80+n*235)+'" y="254" fill="'+color+'">● '+name+'</text>');
  });
}
write('rice.svg',graph.join('\n')+'\n</svg>\n');
