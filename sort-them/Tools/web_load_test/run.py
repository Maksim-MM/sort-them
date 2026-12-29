import re,http.server,os,sys,time,socketserver,threading,subprocess,tempfile,shutil,signal
B=os.getcwd()+'/'
CH='/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'
HOOK='''<script>(function(){%s var l=console.log;function rep(k,m){navigator.sendBeacon('/__'+k,Math.round(performance.now())+' '+String(m).slice(0,160))}
['log','warn','error'].forEach(function(n){var o=console[n];console[n]=function(m){var s=String(m);if(/SortThem: T /.test(s))rep('T',s.split('\\n')[0].slice(12));else if(/SortThem: (new game|save loaded)/.test(s))rep('ready',s.split('\\n')[0]);else if(n!='log'||/UnityCache/.test(s))rep(n,s.split('\\n')[0]);o.apply(console,arguments)}})})()</script>'''
class Srv:
    def __init__(s,name,root,mode,mbps,secs,q=''):
        s.q=q
        s.name,s.root,s.mode,s.rate,s.secs=name,B+root,mode,mbps*125000,secs
        s.log=[];s.lock=threading.Lock();s.next=0;s.t0=time.time();s.ready=None
        me=s
        class H(http.server.SimpleHTTPRequestHandler):
            protocol_version='HTTP/1.1'
            def __init__(h,*a,**k): super().__init__(*a,directory=me.root,**k)
            def log_message(h,*a): pass
            def end_headers(h):
                if h.path.split('?')[0].endswith('.unityweb'): h.send_header('Content-Encoding','br')
                h.send_header('Cache-Control','max-age=31536000' if h.path!='/' and 'index' not in h.path else 'no-store'); super().end_headers()
            def do_POST(h):
                d=h.rfile.read(int(h.headers['Content-Length'])).decode(); k=h.path[3:]
                me.log.append(f'   {k}: {d}'); 
                if k=='ready' and me.ready is None: me.ready=int(d.split()[0])
                h.send_response(204); h.send_header('Content-Length','0'); h.end_headers()
            def copyfile(h,src,dst):
                while True:
                    b=src.read(32768)
                    if not b: return
                    with me.lock:
                        n=max(time.time(),me.next); me.next=n+len(b)/me.rate
                    time.sleep(max(0,n-time.time())); dst.write(b)
            def do_GET(h):
                p=h.path.split('?')[0]; t=time.time()-me.t0; bad=t<me.secs; m=me.mode
                if p in('/','/index.html'):
                    x=open(me.root+'/index.html').read().replace('<head>','<head>'+HOOK%('delete window.DecompressionStream;' if m=='nods' else ''),1).encode()
                    h.send_response(200); h.send_header('Content-Type','text/html'); h.send_header('Content-Length',str(len(x))); h.end_headers(); h.wfile.write(x); return
                big='/Build/' in p or 'cars_' in p or p.endswith('settings.json')
                if m=='nobin' and p.endswith('.bin') and 'cars' in p: me.log.append(f'{t:5.1f}s 404 {p[-30:]}'); return h.send_error(404)
                if bad and (m=='wasm' and p.endswith('wasm.unityweb') or m=='bin' and p.endswith('bundle.bin')):
                    d=open(me.root+p,'rb').read(); me.log.append(f'{t:5.1f}s CUT {p[-30:]}')
                    h.send_response(200); h.send_header('Content-Length',str(len(d))); h.end_headers(); h.wfile.write(d[:len(d)//2]); h.wfile.flush(); h.close_connection=True; h.connection.close(); return
                if bad and m=='settings' and p.endswith('settings.json'):
                    me.log.append(f'{t:5.1f}s DROP settings'); h.close_connection=True; h.connection.close(); return
                if big: me.log.append(f'{t:5.1f}s get {p[-34:]} {"cond" if h.headers.get("If-Modified-Since") else ""}')
                try: super().do_GET()
                except OSError: pass
        class T(socketserver.ThreadingMixIn,http.server.HTTPServer): daemon_threads=True; request_queue_size=64
        s.srv=T(('127.0.0.1',0),H); threading.Thread(target=s.srv.serve_forever,daemon=True).start()
def run(s,prof=None,limit=55):
    prof=prof or tempfile.mkdtemp(prefix='chr_'); s.t0=time.time(); s.next=0
    url=f'http://127.0.0.1:{s.srv.server_port}/index.html{s.q}'; g=lambda k,d:(re.search(k+r'=([\w,]+)',s.q) or [0,d])[1]
    dbg=9300+s.srv.server_port%500; use='cpu=' in s.q or 'shots=' in s.q or 'mob=' in s.q
    c=subprocess.Popen([CH,'--headless=new','--use-angle=metal','--window-size=1280,720','--no-first-run','--mute-audio',*(['--disable-frame-rate-limit','--disable-gpu-vsync'] if 'nolimit' in s.q else []),*([f'--remote-debugging-port={dbg}'] if use else []),'--user-data-dir='+prof,'about:blank' if use else url],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
    n=subprocess.Popen(['node',os.path.dirname(os.path.abspath(__file__))+'/cdp.js',str(dbg),url,g('cpu','1'),g('mob','0'),tempfile.gettempdir()+'/web_load_'+re.sub(r'\W+','_',s.name),g('shots','')]) if use else None
    e=time.time()+limit
    while time.time()<e and s.ready is None: time.sleep(.2)
    time.sleep(1.5 if not n or 'shots=' not in s.q else 5); n and n.kill(); c.terminate(); c.wait(); s.prof=prof
def batch(L,limit=55):
    S=[Srv(*a) for a in L]; th=[threading.Thread(target=run,args=(s,None,limit)) for s in S]
    [x.start() for x in th]; [x.join() for x in th]
    for s in S:
        print(f'### {s.name}: READY {s.ready} ms'); seen=[]
        for l in s.log:
            if l not in seen: seen.append(l)
        print('\n'.join(seen[:22]))
    return S
if __name__=='__main__':
    S=batch(eval(sys.argv[1]),int(sys.argv[2]) if len(sys.argv)>2 else 55)
    if len(sys.argv)>3:
        s=S[int(sys.argv[3])]; s.ready=None; s.log=['--- second visit']; time.sleep(1); run(s,s.prof); print('### second visit READY',s.ready); print('\n'.join(dict.fromkeys(s.log)))
    for s in S: shutil.rmtree(s.prof,ignore_errors=True)
