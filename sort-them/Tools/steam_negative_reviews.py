import re, html, json, sys, time, urllib.request, urllib.parse
apps = {"librarian":4197610,"ducks":4992070,"playrooms":5037510,"cards":5463710,"coins":5302870}
PAGES = 8
def get(url):
    req=urllib.request.Request(url,headers={"User-Agent":"Mozilla/5.0"})
    return urllib.request.urlopen(req,timeout=40).read().decode("utf-8","replace")
rev_re = re.compile(r'<div class="hours">(.*?)</div>.*?<div class="apphub_CardTextContent">\s*<div class="date_posted">(.*?)</div>(.*?)</div>', re.S)
def parse(page):
    out=[]
    for hrs,date,t in rev_re.findall(page):
        t=re.sub(r'<br\s*/?>','\n',t); t=re.sub(r'<[^>]+>','',t)
        out.append({"text":html.unescape(t).strip(),"hours":hrs.strip(),"date":date.strip()})
    return out
for name, appid in apps.items():
    url=f"https://steamcommunity.com/app/{appid}/negativereviews/?browsefilter=toprated&filterLanguage=all&p=1"
    allr=[]
    for i in range(PAGES):
        try: page=get(url)
        except Exception as e: print(name,"err",e); break
        rs=parse(page)
        if not rs: break
        allr+=rs
        fm=re.search(r'<form method="GET" id="MoreContentForm\d+".*?action="([^"]+)">(.*?)</form>', page, re.S)
        if not fm: break
        params=re.findall(r'name="([^"]*)" value="([^"]*)"', fm.group(2))
        url=fm.group(1)+"?"+urllib.parse.urlencode(params)
        time.sleep(1.2)
    seen=set(); uniq=[]
    for r in allr:
        if r["text"] in seen: continue
        seen.add(r["text"]); uniq.append(r)
    json.dump(uniq,open(f"{name}.json","w"),ensure_ascii=False,indent=1)
    print(name, "reviews", len(uniq), "chars", sum(len(r["text"]) for r in uniq))
