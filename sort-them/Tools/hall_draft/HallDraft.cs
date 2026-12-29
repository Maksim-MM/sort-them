using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using SortThem;
public static class Hall {
 const string Main="Assets/_Game/Scenes/Main.unity"; static float e;
 static float L(float t,float a,float b,float sa,float sb)=>t+Mathf.Lerp(sa,sb,Mathf.InverseLerp(a,b,t));
 static float G(float t){ if(t<-9.88f) return L(t,-13.13f,-9.88f,0,e); return L(t,-8.12f,-4.87f,e,2*e); }
 static float H(float t)=>L(t,-13.65f,-4.35f,0,2*e);
 static Vector3 GV(Vector3 p)=>new Vector3(G(p.x),p.y,G(p.z));
 public static string A45()=>Build(1.25f,"45"); public static string A55()=>Build(2.25f,"55"); public static string A65()=>Build(3.25f,"65");
 static void Stretch(Transform t,bool lamp){ Vector3 lc,ls; var mf=t.GetComponent<MeshFilter>(); var bc=t.GetComponent<BoxCollider>(); if(mf&&mf.sharedMesh){lc=mf.sharedMesh.bounds.center;ls=mf.sharedMesh.bounds.size;} else if(bc){lc=bc.center;ls=bc.size;} else return;
  var c=t.TransformPoint(lc); var axes=new[]{t.right,t.up,t.forward}; var sc=t.localScale; var nc=c;
  foreach(int w in new[]{0,2}){ int a=0; for(int k=1;k<3;k++) if(Mathf.Abs(axes[k][w])>Mathf.Abs(axes[a][w])) a=k; float size=Mathf.Abs(ls[a]*t.lossyScale[a]); float lo=H(c[w]-size/2),hi=H(c[w]+size/2); nc[w]=(lo+hi)/2; if(!lamp&&size>1e-4f) sc[a]*=(hi-lo)/size; }
  t.localScale=sc; t.position+=nc-t.TransformPoint(lc); }
 static string Build(float extra,string tag){ e=extra; if(EditorApplication.isPlaying) return "PLAYING"; var act=SceneManager.GetActiveScene(); if(act.isDirty) return "DIRTY "+act.path;
  string sp="Assets/_Game/Scenes/HallDraft_"+tag+".unity", lp="Assets/_Game/Data/LevelLayout_HallDraft_"+tag+".asset";
  AssetDatabase.DeleteAsset(lp); if(act.path==sp) EditorSceneManager.OpenScene(Main); AssetDatabase.DeleteAsset(sp);
  if(!AssetDatabase.CopyAsset(Main,sp)||!AssetDatabase.CopyAsset("Assets/_Game/Data/LevelLayout.asset",lp)) return "copy failed";
  var s=EditorSceneManager.OpenScene(sp); var roots=s.GetRootGameObjects().ToDictionary(r=>r.name,r=>r.transform);
  var room=roots["Room"]; foreach(var t in room.GetComponentsInChildren<Transform>(true)){ if(t.name.StartsWith("Rug")) continue; Stretch(t,t.name.StartsWith("Lamp")); }
  foreach(var t in room.GetComponentsInChildren<Transform>(true)){ if(t.name=="Rug_WestAisle") t.position=GV(t.position); if(t.name=="Rug_Shop") t.position+=new Vector3(2*e,0,e); }
  foreach(Transform r in roots["Racks"]) r.position=GV(r.position);
  foreach(var n in new[]{"UpgradeTerminal","SlotMachine","SlotMachineReels","Player","Blueprints"}) roots[n].position+=new Vector3(2*e,0,e);
  foreach(var n in new[]{"Doors","Counter"}) roots[n].position+=new Vector3(2*e,0,2*e);
  var src=roots["GameManager"].Find("ScatterSource"); if(src) src.position=GV(src.position);
  roots["Tutorial"].gameObject.SetActive(false);
  var gm=Object.FindFirstObjectByType<GameManager>(); var lay=AssetDatabase.LoadAssetAtPath<LevelLayoutData>(lp); gm.Layout=lay; gm.DisableSave=true;
  for(int i=0;i<lay.Instances.Length;i++) lay.Instances[i].Position=GV(lay.Instances[i].Position); for(int i=0;i<lay.Collectibles.Length;i++) lay.Collectibles[i].Position=GV(lay.Collectibles[i].Position);
  string st=Settle(gm,lay); EditorUtility.SetDirty(lay); EditorUtility.SetDirty(gm); AssetDatabase.SaveAssetIfDirty(lay); EditorSceneManager.MarkSceneDirty(s); bool ok=EditorSceneManager.SaveScene(s);
  return $"aisle={3.25f+e} saved={ok} mode={Physics.simulationMode} {st}"; }
 static string Settle(GameManager gm,LevelLayoutData lay){ var prev=Physics.simulationMode; Physics.simulationMode=SimulationMode.Script; var root=new GameObject("__S").transform; try{ var cars=new List<CarInstance>(); CarSpawner.SpawnFromLayout(lay,root,cars); foreach(var c in cars){c.SetDisplayScale(gm.Config.LooseScale);c.Body.isKinematic=false;c.Body.WakeUp();} Physics.SyncTransforms();
   var sw=System.Diagnostics.Stopwatch.StartNew(); int n=0,aw=0; float ms=0; while(n<4000&&sw.Elapsed.TotalSeconds<60){ Physics.Simulate(.02f); n++; if(n%50!=0) continue; aw=0;ms=0; foreach(var c in cars) if(!c.Body.IsSleeping()){aw++;ms=Mathf.Max(ms,c.Body.linearVelocity.magnitude);} if(aw==0||(n>=400&&ms<.02f)) break; }
   double sec=sw.Elapsed.TotalSeconds; int lost=0; float mv=0; for(int i=0;i<cars.Count;i++){ var p=cars[i].transform.position; if(p.y<-.2f){lost++;continue;} mv+=Vector3.Distance(p,lay.Instances[i].Position); var q=cars[i].transform.rotation; if((q*Vector3.up).y<0) q*=Quaternion.Euler(0,0,180); lay.Instances[i].Position=p; lay.Instances[i].Rotation=q; }
   string z=""; foreach(var (nm,f) in new (string,System.Func<Vector3,bool>)[]{("west",p=>p.z>-4+2*e),("south",p=>p.x>-4+2*e),("corner",p=>p.x<=-4+2*e&&p.z<=-4+2*e)}){ var y=lay.Instances.Select(x=>x.Position).Where(f).Select(p=>p.y).OrderBy(v=>v).ToList(); z+=$" {nm}:{y.Count} p90={y[(int)(y.Count*.9f)]:F2} max={y[y.Count-1]:F2}"; }
   return $"steps={n} sec={sec:F1} awake={aw} vmax={ms:F3} lost={lost} avgMove={mv/cars.Count:F2}{z}"; } finally{ Object.DestroyImmediate(root.gameObject); Physics.simulationMode=prev; } }
 public static string Shots(){ var tag=SceneManager.GetActiveScene().name; var racks=Object.FindObjectsByType<RackController>(FindObjectsSortMode.None).ToDictionary(r=>r.Category.CategoryID); var go=new GameObject("c"){hideFlags=HideFlags.HideAndDontSave}; var cam=go.AddComponent<Camera>(); var rt=new RenderTexture(960,540,24); cam.targetTexture=rt; cam.fieldOfView=70; cam.nearClipPlane=.05f; var o=new Texture2D(1920,540,TextureFormat.RGB24,false);
  var a=racks["cat_sedans"].transform.position; var b=racks["cat_classicsport"].transform.position; float mx=(a.x+.41f+b.x-.41f)/2; float z0=a.z-3.9f;
  for(int k=0;k<2;k++){ cam.transform.position=new Vector3(mx,1.7f,k==0?z0-6f:a.z); cam.transform.rotation=k==0?Quaternion.Euler(8,0,0):Quaternion.Euler(0,-90,0); cam.Render(); cam.Render(); RenderTexture.active=rt; o.ReadPixels(new Rect(0,0,960,540),k*960,0); RenderTexture.active=null; }
  o.Apply(); System.IO.File.WriteAllBytes("/private/tmp/claude-501/s/297603042000/scratchpad/hall_"+tag+".jpg",o.EncodeToJPG(88)); cam.targetTexture=null; Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(o); return tag; }
}
