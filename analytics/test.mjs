import {DatabaseSync} from "node:sqlite";
import {timingSafeEqual} from "node:crypto";
import {readFileSync} from "node:fs";
import assert from "node:assert/strict";
import {randomUUID} from "node:crypto";
const pass=randomUUID();
const page=readFileSync("dashboard.html","utf8");
const code=readFileSync("worker.js","utf8").replace('import page from "./dashboard.html";',"").replace("export default","return");
const worker=new Function("page","crypto",code)(page,{subtle:{timingSafeEqual}});
const sql=new DatabaseSync(":memory:");
const db={
 prepare(query){
  const stmt=sql.prepare(query);
  let args=[];
  return {bind(...v){args=v;return this},run:()=>stmt.run(...args),first:()=>stmt.get(...args),all:()=>stmt.all(...args)};
 },
 batch:queries=>queries.map(q=>({results:q.all()}))
};
const env={ADMIN_PASSWORD:pass,DB:db};
const mf={
 dispatchFetch(url,opts){
   if(opts.body)opts.headers["Content-Length"]=Buffer.byteLength(opts.body);
   return worker.fetch(new Request(url,opts),env);
 },
 dispatchScheduled:()=>worker.scheduled({},env),
 dispose:()=>sql.close()
};
try{
 await db.prepare(readFileSync("schema.sql","utf8")).run();
 const get=(path,auth=true)=>mf.dispatchFetch("http://localhost/"+path,{headers:auth?
   {Authorization:"Basic "+btoa("admin:"+pass)}:{}});
 const post=data=>mf.dispatchFetch("http://localhost/v1/event",
   {method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(data)});
 assert.equal((await get("",false)).status,401);
 assert.equal((await get("stats",false)).status,401);
 const html=await (await get("")).text();
 assert.match(html,/Статистика/);
 new Function(html.split("<script>")[1].split("</script>")[0]);
 assert.equal((await (await get("stats")).json()).monthly,0);
 const record={id:"a".repeat(32),version:"1.1.13",event:"hub"};
 for(const extra of [{name:"unknown"},{event:"private.lnk"},{version:"user"},{id:"invalid"}])
   assert.equal((await post({...record,...extra})).status,400);
 for(const event of ["hub","hub","Vodka","LMB"])
   assert.equal((await post({...record,event})).status,204);
 for(const [day,id] of [[1,"a"],[6,"b"],[7,"c"],[29,"d"],[30,"e"]])
   await db.prepare("INSERT INTO activity(day,installation,version,starts) VALUES(date('now',?),?,'1.1.12',1)")
     .bind("-"+day+" days",id.repeat(32)).run();
 await mf.dispatchScheduled();
 const s=await (await get("stats")).json();
 assert.deepEqual([s.today,s.weekly,s.monthly,s.returning_count],[1,2,4,1]);
 assert.equal(s.builds.Vodka,1);assert.equal(s.builds.LMB,1);
 assert.equal(s.days.at(-1).starts,2);
 assert.equal(s.versions.find(x=>x.version==="1.1.13").total,1);
 assert.equal(JSON.stringify(s).includes(record.id),false);
 assert.equal((await db.prepare("SELECT count(*) n FROM activity").first()).n,5);
 console.log("PASS dashboard auth, input, dates, repeat visits, versions, counters, cleanup");
}finally{await mf.dispose()}
