// Regenerate with node tools/StarLoom.cjs in the ProjectZenith source root.
// PZ custom sprite rasters, shared with the approved pixel preview.
// No font, network, image generation, or external module is used by the build.
'use strict';
const z=require('node:zlib'),fs=require('node:fs'),p=require('node:path'),assert=require('node:assert/strict');
const be=n=>{let b=Buffer.alloc(4);b.writeUInt32BE(n>>>0);return b};
const table=Array.from({length:256},(_,r)=>{for(let i=0;i<8;i++)r=(r&1?0xedb88320:0)^(r>>>1);return r>>>0});
function crc(b){let r=-1;for(let t of b)r=(r>>>8)^table[(r^t)&255];return (r^-1)>>>0}
function chunk(k,d=Buffer.alloc(0)){let v=Buffer.concat([Buffer.from(k),d]);return Buffer.concat([be(d.length),v,be(crc(v))])}
function img(width=512,height=512){return {width,height,data:Buffer.alloc(width*height*4)}}
function png(im){
 const {width:w,height:h,data:d}=im,raw=Buffer.alloc((4*w+1)*h);
 for(let j=0;j<h;j++)d.copy(raw,(4*w+1)*j+1,j*w*4,(j+1)*w*4);
 return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([be(w),be(h),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(raw,{level:9})),chunk('IEND')])
}
function save(path,im){fs.mkdirSync(p.dirname(path),{recursive:true});fs.writeFileSync(path,png(im))}

const shadePixels=new Map();
function raster(width,height){
 const image=img(width,height);
 c={image,globalAlpha:1,fillStyle:'#ffffff',fillRect(x,y,w,h){
  let rgb=shadePixels.get(this.fillStyle);
  if(!rgb){rgb=Buffer.from(this.fillStyle.slice(1),'hex');shadePixels.set(this.fillStyle,rgb)}
  const a=this.globalAlpha;
  for(let j=max(0,y);j<min(height,y+h);j++)for(let i=max(0,x);i<min(width,x+w);i++){
   const off=(j*width+i)*4,data=image.data,back=(1-a)*data[off+3]/255,alpha=a+back;
   if(alpha<=0)continue;
   for(let k=0;k<3;k++)data[off+k]=round((rgb[k]*a+data[off+k]*back)/alpha);
   data[off+3]=round(255*alpha);
  }
 }};
 return image;
}
const pi=Math.PI, tau=2*pi, {sin,cos,round,abs,sqrt,floor,ceil,max,min,pow,atan2,hypot}=Math;
let mode=0,frame=0,paused=false,slow=false,blades=true,lens=true,showSpirit=true;
let c,W,H,bank;
const clamp=(n,lo=0,hi=1)=>max(lo,min(hi,n)),ease=v=>(v=clamp(v),v*v*(3-2*v)),lerp=(a,b,f)=>a+(b-a)*f;
const add=(a,x,y)=>[a[0]+x,a[1]+y], polar=(a,r,t)=>add(a,r*cos(t),r*sin(t)), mix=(a,b,t)=>[lerp(a[0],b[0],t),lerp(a[1],b[1],t)], distance=(a,b)=>hypot(a[0]-b[0],a[1]-b[1]), ang=(a,b)=>atan2(b[1]-a[1],b[0]-a[0]);
const gold="#ffd584",white="#fff8df",pink="#fbc4ff",sky="#84faff",violet="#c16dff",blue="#5992ff",red="#ff526b";
function pixel(x,y,color,a=1,n=1,m=n){if(a<=0)return;c.globalAlpha=min(a,1);c.fillStyle=color;c.fillRect(round(x),round(y),round(n),round(m))}
function line(a,b,color,alpha=1,n=1){
if(alpha<=.003)return;
let x=round(a[0]),y=round(a[1]),X=round(b[0]),Y=round(b[1]),sx=x<X?1:-1,sy=y<Y?1:-1,dx=abs(X-x),dy=-abs(Y-y),e=dx+dy;
c.fillStyle=color;c.globalAlpha=clamp(alpha);
for(let k=0;k<1450;k++){c.fillRect(x-(n>>1),y-(n>>1),n,n);if(x===X&&y===Y)break;let d=2*e;if(d>=dy){e+=dy;x+=sx}if(d<=dx){e+=dx;y+=sy}}
}
function chain(pts,col,a=1,n=1){for(let i=1;i<pts.length;i++)line(pts[i-1],pts[i],col,a,n)}
function shape(pts,col,a=1){if(a<=0)return;let ym=ceil(max(...pts.map(p=>p[1])));for(let y=floor(min(...pts.map(p=>p[1])));y<=ym;y++){let cuts=[];for(let j=0,k=pts.length-1;j<pts.length;k=j++){let [x1,y1]=pts[k],[x2,y2]=pts[j];if((y1>y)!=(y2>y))cuts.push(lerp(x1,x2,(y-y1)/(y2-y1)))}cuts.sort((a,b)=>a-b);for(let j=0;j+1<cuts.length;j+=2)pixel(cuts[j],y,col,a,max(1,round(cuts[j+1])-round(cuts[j])),1)}}
function circle(p,r,col,a=1,f=1,start=-pi/2,aspect=1){if(a<=0||r<1||f<=0)return;let last;let n=ceil(r*5*f);for(let i=0;i<=n;i++){let theta=start+tau*f*i/n,b=add(p,r*cos(theta),aspect*r*sin(theta));if(last)line(last,b,col,a);last=b}}
function haze(){} // emitted at draw time
function spark(p,r,col=gold,a=1){let [x,y]=p;if(a<.006||r<.2)return;let u=round(r);haze(p,2*r,col,.35*a);line([x-u,y],[x+u,y],col,a*.8);line([x,y-u-1],[x,y+u+1],col,a*.8);if(u>3)pixel(x-1,y-1,col,a*.6,3);pixel(x,y,white,a)}
function soulUnit(type,p,theta,a,weight,time,n){
if(a<.01)return;
let u=cos(theta)*weight,v=sin(theta)*weight;
const at=(x,y)=>[p[0]+x*u-y*v,p[1]+x*v+y*u], shade="#0a112c",deep="#202659",iron="#50519a",silver="#d0d5ff",azure="#1785ba",ice="#5deafb",bronze='#be7444';
function poly(q,color,edge=null,opa=1){let pts=q.map(([x,y])=>at(x,y));shape(pts,color,a*opa);if(edge)chain(pts.concat([pts[0]]),edge,a*opa)}
function path(q,color,opa=1,w=1){chain(q.map(([x,y])=>at(x,y)),color,a*opa,w)}
function gem(x,y,d){let wh=at(x,y);spark(wh,d,sky,a);pixel(wh[0],wh[1],white,a)}
const phase=.55+.45*sin(time*6-n*1.2);
if(type===1){
poly([[-9,-2],[-13,-12],[-4,-10],[2,-6],[7,-8],[10,-2],[7,6],[1,9],[-8,5]],deep,shade);
poly([[-11,-10],[-5,-9],[5,-4],[-5,-4]],iron);path([[-12,-11],[-6,-10],[2,-6]],silver);
poly([[-9,-4],[-2,-7],[6,-7],[10,-1],[8,5],[3,8],[-8,5],[-5,2]],iron,shade);
poly([[-7,2],[2,5],[7,3],[6,6],[2,7],[-7,4]],azure);path([[-5,4],[2,6],[6,4]],ice);
poly([[7,-5],[4,0],[5,5],[-5,2],[-2,-1],[-7,-5],[0,-4]],deep);
path([[5,-6],[2,-2],[3,4]],bronze,1,2);
path([[5,-6],[2,-3],[2,1],[3,3]],gold);
path([[-8,-5],[-2,-6],[1,-4]],silver);path([[-7,-4],[0,0],[2,-1]],'#7878b0');
path([[-8,1],[-5,-1],[-2,0],[-6,2],[-9,1]],'#339fcd');
gem(-3,0,1.6+phase);
if(n%2===0){path([[-12,-11],[-6,-9],[-3,-8]],gold);pixel(...at(-8,-8),white,a)}
}else if(type===2){
poly([[7,-7],[12,0],[7,7],[2,5],[-5,6],[-12,3],[-29,0],[-9,-5],[0,-4]],shade,'#070d23');
poly([[4,-4],[-9,-4],[-27,0],[-6,2],[1,4]],iron);path([[-27,0],[-9,-4],[-3,-4],[1,-5]],silver);
path([[-23,0],[-9,-2],[-3,-2],[1,0]],sky);path([[-24,0],[-7,2],[-1,5]],'#708ddb');
poly([[-10,-11],[-2,-8],[2,-5],[6,-3],[-2,-2]],iron,shade);
path([[-9,-10],[-3,-8],[5,-3]],gold);path([[-8,9],[0,3],[6,3]],gold);
poly([[-4,0],[1,-6],[10,0],[2,6]],deep,bronze);path([[-3,0],[1,-4],[7,0],[1,4],[-3,0]],gold);gem(1,0,3);
}else{
// Original PZ crown, crescent jaw and split, stepped antlers.
poly([[-19,-5],[-27,-24],[-16,-19],[-8,-17],[-13,-24],[0,-15],[6,-7]],deep,shade);
path([[-26,-23],[-17,-18],[-8,-16],[-2,-8]],gold,1,2);
path([[-24,-22],[-10,-15],[-6,-11]],white);
path([[-12,-23],[-6,-16],[-1,-13]],gold);path([[-18,-14],[-9,-11],[-4,-7]],silver);
poly([[-8,-8],[-21,-10],[-15,-4],[-20,6],[-9,3],[-17,12],[-8,11],[-12,17],[1,11],[8,6],[8,-6]],iron,shade);
path([[-20,-9],[-15,-7],[-8,-7]],silver);
path([[-19,5],[-8,0],[-4,-5]],sky);path([[-16,11],[-9,8],[-5,6]],ice);path([[-11,16],[-3,11],[2,7]],silver);
poly([[-10,-9],[0,-13],[11,-8],[13,-1],[20,1],[21,6],[15,9],[6,8],[2,12],[-7,8],[-10,0]],deep,shade);
poly([[-9,-9],[0,-12],[7,-9],[11,-3],[2,-5],[-4,-2]],iron);path([[-8,-9],[0,-12],[7,-8]],silver);
poly([[-10,-12],[-1,-7],[6,-8],[10,-4],[14,-4],[9,0],[1,0],[-3,-4]],shade);
path([[-13,-14],[-4,-8],[4,-7],[8,-4],[14,-4]],bronze,1,3);
path([[-15,-16],[-5,-9],[4,-7],[8,-4],[14,-4]],gold);path([[-8,-11],[-3,-9],[4,-7]],white);
poly([[3,-3],[12,0],[15,2],[20,2],[19,5],[9,4],[6,2]],iron);
path([[10,0],[14,2],[20,1]],silver);path([[17,2],[18,3]],shade);
path([[1,7],[7,5],[15,6],[20,5]],shade,1,2);path([[7,7],[14,8],[19,6]],gold);path([[10,6],[11,7],[13,6]],white);
poly([[-9,-2],[-3,1],[3,4],[-5,9],[-6,3]],'#344783',shade);
path([[-13,-4],[-5,1],[2,4],[-3,8],[-9,10]],gold);
path([[-4,11],[1,8],[3,8]],sky);
path([[-4,-4],[2,-1],[8,-2],[4,1],[1,2]],ice,1,2);gem(3,-1,3.4+phase);
path([[5,7],[0,12],[-3,14],[-12,15+sin(time*7)*2],[-20,20+sin(time*8)*3]],ice,.9);
path([[14,5],[10,9],[5,11],[1,16],[-4,19+sin(time*5)*2]],gold,.89);
path([[-4,-10],[-1,-18],[1,-14],[3,-11],[1,-8]],gold);gem(0,-11,1.4)
}}
function drawStaff(a,p,t,angl,amount,flash){
if(amount<.002)return;
const hand=p,at=(x,y)=>add(hand,x*cos(angl)-y*sin(angl),x*sin(angl)+y*cos(angl));
let start=at(-17*amount,0),end=at(33*amount,0);
line(start,end,'#170f2c',a,5);line(start,end,'#565b9b',a,3);line(start,end,sky,.95*a);line(at(-14*amount,1),at(33*amount,1),gold,.84*a);
spark(start,2,gold,a);let k=ease((amount-.52)/.48)*a;
// The two swept gold fins frame a curled, blue-backed dragon and a floating star.
const face=(pts,fill,stroke='#12142e')=>{
 const q=pts.map(([x,y])=>at(x,y));shape(q,fill,k);chain(q.concat([q[0]]),stroke,k)};
const rim=(pts,col,w=1)=>chain(pts.map(([x,y])=>at(x,y)),col,k,w);
for (const x of [-13,-6,9,18,21])rim([[x-1,-2],[x,1],[x+1,2]],gold);
face([[17,-1],[25,-8],[22,-13],[30,-10],[35,-13],[42,-11],[48,-4],[42,-6],[34,-5],[29,-1],[32,6],[36,9],[32,11],[23,4]],'#2a4394');
face([[24,-5],[27,-11],[34,-15],[32,-11],[39,-12],[36,-8],[28,-5]],'#4cb6dd');
rim([[19,-1],[24,-6],[26,-10],[33,-14]],gold);
rim([[27,-6],[31,-9],[37,-10],[42,-8],[45,-6]],sky);
face([[29,-7],[36,-10],[40,-7],[39,-5],[45,-3],[43,0],[37,-1],[34,-3],[29,-2]],'#437ac4');
rim([[31,-5],[35,-7],[39,-6]],gold);rim([[35,-5],[36,-5]],white);
rim([[40,-3],[43,-2]],sky);
face([[20,2],[23,7],[30,12],[36,12],[42,7],[38,8],[32,9],[28,6],[24,1]],'#4689c7');
rim([[21,3],[26,8],[32,11],[37,10],[41,7]],gold);
rim([[23,0],[28,5],[32,6]],sky);
face([[31,3],[35,2],[37,-1],[39,2],[44,3],[39,5],[37,9],[35,5]],'#36baff','#99f8ff');
spark(at(37,3),2.4+flash*2,white,k);
return at(37,3)}

const atlas=raster(4*64,3*64);
for(let i=0;i<4;i++)for(let t=0;t<3;t++)
 soulUnit(t,[i*64+32,t*64+32],0,1,1,i*pi/12,0);
save('Art/ZenithDragon.png',atlas);
const staff=raster(76,38);drawStaff(1,[21,19],0,0,1,0);
save('Art/AstralStaff.png',staff);

// 40x40, one rim, two gems and four different silhouettes inside the seal.
const rimRows=[
'              B','            BBF','          BBFHB','         BFFHHB','        BFHELLB',
'       BFHHLMMB','      BFHHLMBBB','      BFHLMB','     BFELMB','     BHELM B','     BHLMB',
'    BHBLMB','   BMOHBB','  BMOPOHB',' BMQPCPOHB','  BMOPOHB','   BMOMBA',
'    BMBMB','     BMMB','    BHLMMB','    BHLMMB','     BLEMMB','     BHEMMB','      BHLMLB',
'      BHLMNLB','       BLMMNLLB','        BLMFNNLLB','         BLLMMLLB','          BBLNNNB',
'            BBMMB','              BBB'];
const outer={B:'#0c0a1d',C:'#fffefa',F:'#fff1c1',H:'#ffd889',E:'#f5effc',L:'#ec9347',M:'#b96234',N:'#612c29'};
const hues=[['#15e3ca','#affff0','#117276'],['#cc7aff','#fae7ff','#733093'],['#54caff','#c5ffff','#31489b'],['#ff6468','#ffe1b9','#aa3047']];
for(const [id,title] of ['Mirage','Rune','Pact','Scroll'].entries()){
 const tex=raster(40,40),[O,P,Q]=hues[id],pal={...outer,O,P,Q};
 const {B,C,F,H,E,L,M,N}=outer;
 for(const [j,row] of rimRows.entries())for(const [x,ch] of row.split('').entries())if(pal[ch]){
  pixel(x,j+3,pal[ch]);pixel(38-x,j+3,ch==='H'?L:ch==='F'?H:ch==='L'?M:pal[ch]);
 }
 function draw(points,color,edge=B){shape(points,color);chain([...points,points[0]],edge)}
 function mirror(pts,side){return pts.map(([x,y])=>[19+side*x,y])}
 function duo(pts,color,edge=B){for(const side of [-1,1])draw(mirror(pts,side),color,edge)}
 const gem=(x,y,r)=>{for(let k=r;k>=0;k--)for(let j=-k;j<=k;j++)
   pixel(x-k+abs(j),y+j,[C,P,O,Q,H,B][k],1,1+2*(k-abs(j)),1)};
 draw([[19,24],[23,30],[21,36],[19,38],[17,36],[15,30]],L);
 line([19,30],[19,36],F,1,2);
 if(id===0){
  // A reflex bow framing the iris, with a double arrow split.
  duo([[1,11],[5,7],[9,2],[9,9],[6,15],[2,17],[4,19],[9,14],[8,21],[2,25]],'#423b71');
  for(let d of [-1,1]){
   chain(mirror([[1,13],[6,9],[8,5],[7,10],[4,14]],d),P);
   chain(mirror([[1,15],[5,12],[7,9]],d),O);
   chain(mirror([[1,24],[6,21],[8,17]],d),H);
  }
  draw([[19,0],[24,9],[21,9],[21,25],[17,25],[17,9],[14,9]],Q);
  line([19,3],[19,22],P,1,2);pixel(19,2,C);
  draw([[9,17],[15,13],[19,12],[24,13],[29,17],[24,21],[19,22],[15,21]],'#171e45');
  chain([[11,17],[16,14],[22,14],[27,17]],F);
  gem(19,17,4);
 }else if(id===1){
  draw([[19,0],[28,14],[19,27],[10,14]],'#403363');
  chain([[19,2],[26,14],[19,24],[12,14],[19,2]],P,1,2);
  for(let side of [-1,1]){
   chain(mirror([[0,3],[3,11],[7,14],[3,16],[0,24]],side),O);
   chain(mirror([[8,6],[0,18],[8,21],[5,17],[0,7]],side),H);
  }
  gem(19,13,5);gem(19,3,2);
 }else if(id===2){
  duo([[0,12],[3,6],[2,1],[7,6],[8,11],[5,16],[9,15],[6,21],[0,24]],'#303464');
  for(let side of [-1,1]){
   chain(mirror([[3,4],[6,8],[5,13],[2,16]],side),O,1,2);
   chain(mirror([[4,6],[5,10],[2,14]],side),P);
   chain(mirror([[0,20],[5,20],[8,16]],side),H);
   chain(mirror([[2,23],[6,22],[8,20]],side),Q);
  }
  draw([[19,1],[22,10],[19,19],[16,10]],Q);gem(19,10,4);
  draw([[10,15],[15,16],[19,19],[23,16],[28,15],[25,20],[19,23],[13,20]],O);
  chain([[12,16],[19,20],[26,16]],P);line([19,18],[19,21],C);
 }else{
  draw([[13,5],[26,4],[25,13],[28,21],[23,24],[11,24],[13,19],[11,12]],'#bd734e');
  draw([[14,7],[24,6],[23,14],[25,21],[14,22],[15,17],[13,12]],'#f8c083',M);
  for(let y of [3,21]){
   draw([[11,y],[25,y-2],[28,y],[27,y+3],[12,y+5],[10,y+3]],'#633445');
   line([12,y+2],[26,y],H,1,2);line([12,y+1],[26,y-1],F);gem(26,y+1,2);
  }
  chain([[19,6],[16,11],[22,14],[16,18],[21,20]],Q,1,2);
  chain([[13,13],[18,9],[24,12],[20,17],[13,13]],M);gem(19,13,3);
 }
 duo([[0,25],[4,21],[11,19],[8,25],[3,28]],Q);
 for(let d of [-1,1]){chain(mirror([[2,26],[8,23],[9,21]],d),O,1,2);chain(mirror([[2,25],[8,22]],d),P)}
 gem(19,26,5);gem(19,34,2);
 save('Items/Zenith'+title+'.png',tex);
}

// Target markers. Each cell is 24x24. Only the top left corner is drawn here.
// tML mirrors the same pixels for the other three corners in world space.
{
 const dark='#180f2a',edge='#422040',crimson='#ac244c',rose='#ff4869',lum='#ffb7b3',
       brass='#ae5c34',amber='#ffad43',sun='#ffe393',core='#fffce3',teal='#22868f',
       aqua='#50e8dc',ice='#cdfff4',indigo='#1e395b',plum='#994aee';
 const tex=raster(24*6,24);
 function enamel(points,colors){
   for(let i=0;i<colors.length;i++) {
    const r=colors.length-i-1;
    chain(points.map(([x,y])=>[x-r,y-r]),colors[i],1,2*r+1);
   }
 }
 function crystal(x,y,g){
   let [a,b,d]=g?[brass,amber,sun]:[crimson,rose,lum];
   for(let j=-5;j<=5;j++){
    let r=3-floor(abs(j)*.6);
    for(let i=-r;i<=r;i++)pixel(x+i,y+j,abs(i)==r?dark:i>0||j>2?a:i<0||j>0?b:d);
   }
   pixel(x,y-2,core,1,1,3);
 }
 function crown(x,y,g){
   let [a,b,d]=g?[brass,amber,sun]:[indigo,teal,aqua];
   for(const s of [-1,1]){
    const sym=v=>v.map(([u,w])=>[x+s*u,y+w]);
    if(g){
      enamel(sym([[3,-3],[6,-6],[6,-4]]),[dark,amber]);
      pixel(x+s*6,y-7,sun);
    }
    enamel(sym([[1,4],[5,1],[7,1],[10,-4],[9,0],[8,2],[3,5]]),[dark,a]);
    chain(sym([[2,3],[5,1],[7,1],[10,-4]]),d);
    chain(sym([[5,3],[8,2],[9,0]]),b);
    pixel(x+s*10,y-4,core);
    enamel(sym([[2,-1],[4,1],[1,5]]),[dark,b]);
    pixel(x+s*3,y,core);
   }
   enamel([[x,y-7],[x,y+8]],[dark,a,d]);
   for(let j=-6;j<8;j++)pixel(x,y+j,j<3?core:g?sun:ice);
   enamel([[x-2,y-1],[x,y-4],[x+2,y-1],[x,y+3],[x-2,y-1]],[dark,g?sun:ice]);
   pixel(x-1,y-2,g?plum:teal,1,3,3);
   pixel(x,y-2,core,1,1,2);
   pixel(x,y+10,d);
 }
 for(let j=0;j<2;j++){
   const x=j*24, warm=j?amber:rose,hi=j?sun:lum;
   const rel=pts=>pts.map(([u,v])=>[x+u,v]);
   // Match the swept horns of the helmet and the narrow gold halo trim.
   const wine='#681e45',steel='#9f829f',gilt=j?sun:'#d9a277';
   for(const swap of [false,true]){
     const blade=pts=>rel(pts.map(([i,k])=>swap?[k,i]:[i,k]));
     const wing=blade([[5,8],[10,4],[16,4],[22,1],[20,6],[15,9],[10,10],[8,12]]);
     shape(wing,dark);chain([...wing,wing[0]],dark,1,2);
     shape(blade([[7,8],[11,5],[16,5],[21,3],[18,7],[10,9]]),wine);
     chain(blade([[9,6],[16,5],[21,3]]),gilt);
     chain(blade([[10,7],[16,6],[19,5]]),warm);
     chain(blade([[10,9],[15,8],[17,7]]),j?amber:steel);
     chain(blade([[14,5],[16,5]]),core);
     pixel(...blade([[21,3]])[0],core);
   }
   // Obsidian socket, crimson enamel and a narrow inward point.
   enamel(rel([[7,7],[15,15]]),[dark,edge,warm]);
   chain(rel([[12,12],[16,16]]),hi);
   const gem=rel([[7,1],[13,7],[7,13],[1,7],[7,1]]);
   shape(gem,dark);chain(gem,dark,1,2);
   chain(rel([[2,7],[7,2],[12,7],[7,12],[2,7]]),gilt);
   shape(rel([[7,4],[10,7],[7,10],[4,7]]),j?amber:crimson);
   chain(rel([[5,7],[7,5],[9,7]]),warm);
   pixel(x+7,5,core,1,1,5);pixel(x+6,7,core,1,3,1);
   pixel(x+3,6,core);pixel(x+6,3,core);
   const u=60+x;
   for(const s of [-1,1]){
     enamel([[u+s*5,12],[u+s*8,10]],[dark,warm]);
     if(j)pixel(u+s*9,9,hi);
   }
   enamel([[u-9,9],[u-5,13],[u,16],[u+5,13],[u+9,9]],[dark,edge,warm]);
   chain([[u-8,11],[u,16],[u+8,11]],hi);
   crystal(u,12,j);
   crown(108+x,11,j);
 }
 save('Art/ZenithMarks.png',tex);
 // Calamity samples 28px at half size. Work on a 14px grid so every
 // row and column survives point or bilinear sampling. Keep a white blade,
 // a dark gap between the wings and a second pair of fins on the gold tier.
 function stamp(strong,inset=0){
   const body=strong?'#46203b':'#142044',lit=strong?sun:ice,shade=strong?amber:aqua;
   const dot=(x,y,color)=>pixel(inset+2*x,inset+2*y,color,1,2,2);
   for(let y=0;y<14;y++)for(let x=0;x<14;x++){
     const u=min(x,13-x),v=min(y,13-y),k=min(u,v,u+v-2);
     if(k>=0)dot(x,y,k===0?dark:k===1?shade:body);
   }
   for(const mirror of [false,true]){
     const put=(x,y,col)=>dot(mirror?13-x:x,y,col);
     for(let k=0;k<3;k++){
       put(2+k,4+k,lit);put(2+k,5+k,shade);put(3+k,7+k,shade);
       if(strong && k<2)put(3+k,2+k,core);
     }
     put(5,7,lit);put(5,8,shade);put(5,4,shade);
     for(let k=3;k<=10;k++)put(6,k,k===5?shade:mirror && k>=6?shade:core);
     put(6,2,lit);put(6,11,lit);
   }
 }
 for(const strong of [false,true]){
   const medal=raster(28,28);
   stamp(strong);
   save('Art/Pressure'+(strong?'Gold':'Teal')+'.png',medal);
 }
 const icon=raster(32,32);
 stamp(false,2);
 for(const x of [4,26])for(const y of [4,26])pixel(x,y,sun,1,2,2);
 save('Buffs/ZenithPressure.png',icon);
}

// RC2 uses a linear radial falloff. Store a single neutral mask for the
// entrance and the nine articulated sprites. The game supplies the ink.
{
 const mist=img(64,64);
 for(let y=0;y<64;y++)for(let x=0;x<64;x++){
  const v=Math.max(0,1-Math.hypot(x-31.5,y-31.5)/32);
  if(v<=0)continue;
  const offset=4*(64*y+x);
  mist.data.fill(255,offset,offset+3);
  mist.data[offset+3]=Math.round(255*v);
 }
 save('Art/StardustBloom.png',mist);
}

// The original twelve RC2 arcs are pixel paths, not rotated line segments.
// Each mark rests for 24 ticks and writes for six. Cache only distinct
// frames, then the 42 ticks in which the twelve tips flare and dissolve.
{
 // A faint tip touches the last row during the dissolve. Leave a
 // transparent texel around every crop for filtered screen scales.
 const dial=raster(12*66,10*66);
 for(let frame=0;frame<=114;frame++){
  const h=[33+frame%12*66,33+floor(frame/12)*66];
  const age=frame<=72?0:frame-72+10;
  const r=27+2*ease((age/60-.52)/.5),alpha=1-ease((age/60-.17)/.7);
  for(let i=0;i<12;i++){
   const angle=pi/2+i*pi/6+.034,u=clamp((frame-6*i)/6);
   circle(h,r,'#536498',.61*alpha,.072,angle);
   if(u<=0)continue;
   circle(h,r,sky,alpha,.072*u,angle);
   const tip=polar(h,r,angle+.43*u),[x,y]=tip;
   // Pixel centers sample the preview's small radial gradient.
   for(let v=floor(y-3.3);v<=ceil(y+3.3);v++)
    for(let k=floor(x-3.3);k<=ceil(x+3.3);k++)
     pixel(k,v,gold,.35*.94*alpha*(1-hypot(k+.5-x,v+.5-y)/3.3));
   spark(tip,1.65,gold,.94*alpha);
  }
 }
 save('Art/StardustDial.png',dial);
}
