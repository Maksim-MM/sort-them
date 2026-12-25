try{Object.defineProperty(window,'chrome',{value:undefined,configurable:true})}catch(e){window.__chromeErr=String(e)}
window.__calls=[];window.__alerts=[];window.alert=function(m){window.__alerts.push(String(m))};
window.__media=0;(function(){var p=HTMLMediaElement.prototype.play;HTMLMediaElement.prototype.play=function(){window.__media++;return p.apply(this,arguments)}})();
window.__csp=[];document.addEventListener('securitypolicyviolation',function(e){window.__csp.push(e.violatedDirective+' '+e.blockedURI)});
(function(){
var owned=location.search.includes('owned');var banner=false;setTimeout(function(){banner=true;window.__calls.push('platform shows banner')},3000);
window.__showBanner=function(){banner=true;log('platform shows banner again')};window.__banner=function(){return banner};
function log(n){window.__calls.push(n+' @'+Math.round(performance.now()))}
var product={id:'no_ads_discount',title:'t',description:'d',imageURI:'',price:'150 YAN',priceCurrencyCode:'YAN',priceValue:'150',getPriceCurrencyImage:function(){return ''}};
function fail(){var s=new Promise(function(a,b){setTimeout(function(){b(new Error('404 ()'))},50)});s.finally(function(){});return s}
var player={getUniqueID:function(){return 'u1'},isAuthorized:function(){return true},getName:function(){return 'Tester'},getPhoto:function(){return ''},getPayingStatus:function(){return 'unknown'},getData:function(){return Promise.resolve({})},setData:function(){return Promise.resolve()}};
var sdk={environment:{i18n:{lang:'ru',tld:'ru'},app:{id:'598020'}},deviceInfo:{type:'desktop'},
features:{LoadingAPI:{ready:function(){log('ready')}},GameplayAPI:{start:function(){log('gameplay start')},stop:function(){log('gameplay stop')}}},
shortcut:{canShowPrompt:function(){return Promise.resolve({canShow:false})}},
getPayments:function(){return Promise.resolve({getCatalog:function(){return Promise.resolve([product])},getPurchases:function(){log('getPurchases');return Promise.resolve(owned?[{productID:'no_ads_discount',purchaseToken:'x',purchaseData:{productID:'no_ads_discount'}}]:[])},purchase:function(){log('purchase');return Promise.resolve({purchaseData:{productID:'no_ads_discount',purchaseToken:'x'}})}})},
adv:{getBannerAdvStatus:function(){return Promise.resolve({stickyAdvIsShowing:banner})},showBannerAdv:function(){log('showBannerAdv');banner=true;return Promise.resolve({stickyAdvIsShowing:true})},hideBannerAdv:function(){log('hideBannerAdv, was '+banner);banner=false;return Promise.resolve({stickyAdvIsShowing:false})},
showFullscreenAdv:function(o){log('fullscreen');o.callbacks.onOpen();setTimeout(function(){o.callbacks.onClose(true)},500)},showRewardedVideo:function(o){log('rewarded')}},
leaderboards:{getEntries:function(n){log('getEntries '+n);return n==='carsSorted'?Promise.resolve({entries:[{rank:1,score:120,player:{uniqueID:'u2',publicName:'Anna',getAvatarSrc:function(){return ''}}},{rank:2,score:5,player:{uniqueID:'u1',publicName:'Tester',getAvatarSrc:function(){return ''}}}]}):fail()},setScore:function(n,v){log('setScore '+n+' '+v);return n==='carsSorted'?Promise.resolve():fail()}},
on:function(){},getPlayer:function(){return Promise.resolve(player)},getFlags:function(){return Promise.resolve({})},serverTime:function(){return Date.now()},auth:{openAuthDialog:function(){return Promise.resolve()}}};
window.YaGames={init:function(){log('init');return Promise.resolve(sdk)}};
})();
window.__buf=[];(function(){var s=AudioBufferSourceNode.prototype.start;AudioBufferSourceNode.prototype.start=function(){window.__buf.push((this.buffer?this.buffer.duration.toFixed(1):'none')+' ctx='+this.context.state);return s.apply(this,arguments)}})();

window.__warn=[];(function(){var w=console.warn;console.warn=function(){window.__warn.push(String(arguments[0]));return w.apply(console,arguments)}})();
