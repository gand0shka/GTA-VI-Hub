import page from "./dashboard.html";

const counters = new Map([["hub","starts"],["Darner","darner"],["Foxhound","foxhound"],
  ["LMB","lmb"],["MiniXS","minixs"],["Vodka","vodka"]]);
const headers = {"Cache-Control":"no-store","X-Content-Type-Options":"nosniff",
  "Referrer-Policy":"no-referrer","X-Frame-Options":"DENY"};
const status = code => new Response(null,{status:code,headers});

async function record(req, db) {
  const size = Number(req.headers.get("Content-Length"));
  if (!size || size > 256 || req.headers.get("Content-Type")?.split(";")[0] !== "application/json")
    return status(400);
  const data = await req.json().catch(()=>null);
  if (!data || Object.keys(data).length !== 3 || typeof data.id !== "string" ||
      !/^[0-9a-f]{32}$/.test(data.id) || typeof data.version !== "string" ||
      !/^\d{1,3}\.\d{1,3}\.\d{1,4}$/.test(data.version) || !counters.has(data.event))
    return status(400);
  // The only interpolated identifier comes from the fixed allowlist.
  const key = counters.get(data.event);
  await db.prepare(`INSERT INTO activity(day,installation,version,${key})
    VALUES(date('now'),?,?,1) ON CONFLICT(day,installation) DO UPDATE SET
    version=excluded.version, ${key}=min(${key}+1,1000)`).bind(data.id,data.version).run();
  return status(204);
}

async function stats(db) {
  const queries = [
    "SELECT day,count(*) active,sum(starts) starts FROM recent GROUP BY day ORDER BY day",
    `SELECT count(*) monthly,coalesce(sum(last_day>=date('now','-6 days')),0) weekly,
      coalesce(sum(last_day=date('now')),0) today,coalesce(sum(days>1),0) returning_count
      FROM (SELECT max(day) last_day,count(*) days FROM recent GROUP BY installation)`,
    `SELECT version,count(*) total FROM (SELECT version,row_number() OVER
      (PARTITION BY installation ORDER BY day DESC) rn FROM recent)
      WHERE rn=1 GROUP BY version ORDER BY total DESC`,
    "SELECT sum(darner) Darner,sum(foxhound) Foxhound,sum(lmb) LMB,sum(minixs) MiniXS,sum(vodka) Vodka FROM recent"
  ];
  const [days,summary,versions,builds] = await db.batch(queries.map(q=>db.prepare(
    "WITH recent AS (SELECT * FROM activity WHERE day>=date('now','-29 days')) "+q)));
  return Response.json({date:new Date().toISOString().slice(0,10),days:days.results,
    ...summary.results[0],versions:versions.results,builds:builds.results[0]}, {headers});
}

export default {
  async fetch(req,env) {
    const path=new URL(req.url).pathname;
    if(path==="/v1/event")return req.method==="POST"?record(req,env.DB):status(405);
    if(req.method!=="GET" || !["/","/stats"].includes(path))return status(404);
    if(!env.ADMIN_PASSWORD)return status(503);
    const enc=new TextEncoder();
    const expected=enc.encode("Basic "+btoa("admin:"+env.ADMIN_PASSWORD));
    const actual=enc.encode(req.headers.get("Authorization")||"");
    if(actual.length!==expected.length || !crypto.subtle.timingSafeEqual(actual,expected))
      return new Response(null,{status:401,headers:{...headers,"WWW-Authenticate":'Basic realm="GTA VI Hub"'}});
    if(path==="/stats")return stats(env.DB);
    return new Response(page,{headers:{...headers,"Content-Type":"text/html; charset=utf-8",
      "Content-Security-Policy":"default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'"}});
  },
  async scheduled(event,env) {
    await env.DB.prepare("DELETE FROM activity WHERE day<date('now','-29 days')").run();
  }
};
