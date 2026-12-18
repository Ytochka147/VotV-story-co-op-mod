-- Run the packaged script against fake UE objects, with deterministic game-thread ticks.
local map,hot,queue,lines=nil,nil,{},{}
local function log(s) lines[#lines+1]=s end
local echo=print
print=log
local media={}
Key={F8=8,Y=89,F9=9};ModifierKey={CONTROL=2}
function RegisterKeyBind(key,mods,fn) assert(mods[1]==2);if key==8 then hot=fn else media[key]=fn end end
function ExecuteInGameThread(fn) fn() end
function ExecuteWithDelay(delay,fn) assert(delay>=200);queue[#queue+1]=fn end
function RegisterLoadMapPostHook(fn) map=fn end
local function tick()
    local fn=table.remove(queue,1)
    assert(fn);fn()
end
local id=0
local function object(name)
    id=id+1
    local v={name=name,id=id,x=60,bHidden=false,collides=true,localPlayer=false}
    function v:IsValid() return not self.dead end
    function v:GetClass() return self end
    function v:GetFName() return self end
    function v:ToString() return self.name end
    function v:GetAddress() return self.id end
    function v:IsLocallyControlled() return self.localPlayer end
    function v:GetAttachParentActor() return self.parent end
    function v:K2_GetActorLocation() return {X=self.x,Y=-11.5,Z=30.5} end
    function v:K2_GetActorRotation() return {Pitch=10,Yaw=-35.5,Roll=70} end
    function v:GetActorScale3D() return {X=2,Y=1,Z=1} end
    function v:GetActorEnableCollision() return self.collides end
    function v:SetActorEnableCollision(b) self.collides=b end
    function v:GetAnimInstance() return self.anim end
    return v
end
local function pawn()
    local p=object("mainPlayer_C")
    for _,k in ipairs({"mesh_playerVisible","Mesh"}) do
        p[k]=object("skinned")
        p[k].anim=object("anim");p[k].anim.isOnAtv=false
    end
    return p
end
local me,guest,sofa=pawn(),pawn(),object("prop_sitCouchL_C")
me.localPlayer=true;me.parent=sofa
local actors={mainPlayer_C={me,guest}}
function FindAllOf(k) return actors[k] end
dofile("Runtime/Mods/StoryFurniture/Scripts/main.lua")
tick()
assert(me.collides and guest.collides and not me.Mesh.anim.isOnAtv)
guest.parent=sofa;tick()
assert(not guest.collides and guest.mesh_playerVisible.anim.isOnAtv and guest.Mesh.anim.isOnAtv)
assert(me.collides and not me.Mesh.anim.isOnAtv and sofa.collides)
guest.Mesh.anim.isOnAtv=false;guest.collides=true;sofa.x=60.5
for i=1,7 do tick() end
assert(not guest.collides and guest.Mesh.anim.isOnAtv)
assert(table.concat(lines):find("samples=8 pose=1 collision=0 drift_mm=5",1,true))
-- Simulate native detach + standing animation.
guest.parent=nil;guest.collides=true;guest.Mesh.anim.isOnAtv=false;guest.mesh_playerVisible.anim.isOnAtv=false
tick();assert(guest.collides and not guest.Mesh.anim.isOnAtv and lines[#lines]:find("released"))
guest.parent=object("prop_atv_C");tick();assert(guest.collides and not guest.Mesh.anim.isOnAtv)
local second,third=pawn(),pawn()
guest.parent=sofa;second.parent=object("prop_sitChair_C");third.parent=object("prop_atv_C")
actors.mainPlayer_C={second,me,third,guest};tick()
assert(not guest.collides and not second.collides and third.collides and me.collides)
assert(guest.Mesh.anim.isOnAtv and second.Mesh.anim.isOnAtv and not third.Mesh.anim.isOnAtv)
third.parent=sofa;second.collides=true;second.Mesh.anim.isOnAtv=false
actors.mainPlayer_C={third,me,guest,second};tick()
assert(not guest.collides and not second.collides and not third.collides and second.Mesh.anim.isOnAtv)
second.dead=true;guest.parent=nil;guest.collides=true;guest.Mesh.anim.isOnAtv=false
third.Mesh.anim.isOnAtv=false;third.collides=true;tick()
assert(guest.collides and not guest.Mesh.anim.isOnAtv and not third.collides and third.Mesh.anim.isOnAtv)
guest.parent=sofa;guest.collides=true;third.localPlayer=true;tick()
assert(guest.collides and me.collides)
echo("OK / four players, three seats, independent release, ATV excluded and reordered peers")
actors.mainPlayer_C={guest};tick();assert(guest.collides)
actors.mainPlayer_C={me,guest};guest.bHidden=true;tick();assert(guest.collides)
guest.bHidden=false;guest.parent=object("prop_sitChair_C");me.bHidden=true
map();tick();assert(guest.collides);tick();assert(not guest.collides and guest.Mesh.anim.isOnAtv)
guest.collides=true;guest.GetActorEnableCollision=nil
guest.RootComponent={IsCollisionEnabled=function() return guest.collides end}
tick();assert(not guest.collides)
local a,b=object("poster_C"),object("poster_C")
actors.poster_C={a,b};actors.poster_c_C={a};actors.rug_C={object("rug_C")}
actors.sticker_C={object("sticker_C")};actors.prop_picture_v_C={object("prop_picture_v_C")}
actors.prop_flag_C={object("prop_flag_C")}
local n=#lines;hot()
assert(#lines==n+8 and lines[n+1]:find("BEGIN 6 0",1,true))
assert(lines[n+2]:find("poster 600 -115 305 1000 -3550 7000 2000 1000 1000 0",1,true))
assert(lines[n+8]:find("END",1,true))
actors.poster_C={}; for i=1,401 do actors.poster_C[i]=object("poster_C") end
n=#lines;hot();assert(lines[n+1]:find("BEGIN 400 6",1,true))
echo("OK / two animation layers, collision reset, furniture drift, stand, ATV, map change, snapshot classes and capacity")

local before=#lines
guest.activeInterface=object("ui_tvInterface_C")
guest.activeInterface.radio=object("prop_tv2_C")
media[89]();assert(#lines==before)
me.activeInterface=guest.activeInterface
media[89]();assert(lines[#lines]:find("[StoryMedia] tv",1,true))
me.activeInterface=object("ui_radioInterface_C");me.activeInterface.radio=object("prop_radio_internet_C")
media[89]();assert(lines[#lines]:find("[StoryMedia] radio",1,true))
me.activeInterface.radio.dead=true
media[89]();assert(#lines==before+2)
media[9]();assert(lines[#lines]:find("[StoryMedia] library",1,true))
function FName(s) return s end
local function rows(v)
    return {ForEach=function(self,fn) fn(1,{get=function() return v end}) end}
end
local tex=object("texture")
a.dynmat=object("material");a.filename=object("mine.png")
local gm=object("mainGamemode_C");gm.posters=rows(tex);gm.filenames_posters=rows(a.filename)
function FindFirstOf(s) if s=="mainGamemode_C" then return gm end end
function a.dynmat:K2_GetTextureParameterValue(n) assert(n=="tex");return self.texture end
actors.poster_C={a};actors.poster_c_C={a}
local function probe(want)
    local n=#lines;hot();assert(lines[n+2]:match(" "..want.."%s*$"),lines[n+2])
end
probe(1);a.dynmat.texture=tex;probe(3)
gm.filenames_posters=rows(object("mv_1234567812345678"));probe(4)
gm.filenames_posters=rows(object("other.png"));probe(6)
a.dynmat.texture=object("default");probe(2)
echo("OK / active TV, radio, local user, closed widget, actual texture vs missing, remote, wrong and fallback material")

-- Check that hot-reload waits for the correct folder and never pollutes an unrelated level.
local oldOpen=io.open;local rev=string.rep("a",32)
io.open=function(name,mode)
    assert(name=="StoryCoop.media" and mode=="rb")
    return {read=function(self,n)return rev end, close=function()end}
end
local imported={0,0,0}
function gm:import_radio() imported[1]=imported[1]+1 end
function gm:import_tv() imported[2]=imported[2]+1 end
function gm:importAssets() imported[3]=imported[3]+1 end
function pump(n) for _=1,n do tick() end end
gm.assetFolder="C:/Game/Assets";me.activeInterface=nil;pump(18)
assert(imported[1]==0)
gm.assetFolder="C:/Game/SharedAssets";me.activeInterface=object("ui_tvInterface_C");pump(18)
assert(imported[2]==0)
me.activeInterface=nil;pump(22)
assert(imported[1]==1 and imported[2]==1 and imported[3]==1)
gm.assetFolder="C:/Game/GuestCache/df1234567890/00112233445566778899-1"
rev=string.rep("f",32);pump(22)
assert(imported[1]==2 and imported[2]==2 and imported[3]==2)
rev="broken";pump(18);assert(imported[1]==2)
-- Same revision, different library. The second TV call succeeds but the
-- game's catalog is not populated until the third. Other lists run once.
rev="5c142fff00010001"..string.rep("c",16)
local attempts=0
gm.radioLinks_offlin=rows(tex)
function gm:import_tv()
    attempts=attempts+1
    if attempts==1 then error("gamemode still loading") end
    if attempts==3 then self.tvVids=rows(tex) end
end
pump(42)
assert(attempts==3 and imported[1]==3 and imported[3]==3)
gm.assetFolder="C:/Game/SharedAssets"
gm.tvVids=nil
function gm:import_tv() attempts=attempts+1 end
pump(60)
assert(attempts==7 and imported[1]==4 and imported[3]==4)
assert(table.concat(lines):find("[StoryMedia] incomplete tv",1,true))
echo("OK / TV exception, delayed index, retry only empty catalog, stop after four, folder change")

-- Lab7 uses a per-server Assets directory. Simulate a completed connection
-- clearing the gamemode after the initial import, then a late private path.
local oldEnv=os.getenv
local oldAssets,oldTv,oldRadio=gm.importAssets,gm.import_tv,gm.import_radio
local wanted="C:\\Game\\GuestCache\\df1234567890\\Assets"
os.getenv=function(k) if k=="STORYCOOP_ASSETS_V2" then return wanted end end
local loads,plays,tracks=0,0,0
rev="5c142fff00010001000100"..string.rep("b",10)
gm.assetFolder="C:/Game/Profile/Assets";gm.posters=nil;gm.filenames_posters=nil
function gm:importAssets()
    loads=loads+1
    self.tvVids=nil;self.radioLinks_offlin=nil
    if loads>1 then self.posters=rows(tex);self.filenames_posters=rows(a.filename) end
end
function gm:import_tv() plays=plays+1;self.tvVids=rows(tex) end
function gm:import_radio() tracks=tracks+1;self.radioLinks_offlin=rows(tex) end
pump(42)
assert(gm.assetFolder==wanted and loads==2 and plays==2 and tracks==2)
gm.tvVids=nil;gm.radioLinks_offlin=nil;pump(42)
assert(plays==3 and tracks==3 and loads==2)
gm.posters=nil;gm.filenames_posters=nil;pump(42)
assert(loads==3 and plays==4 and tracks==4)
gm.assetFolder="C:/Game/Personal";me.activeInterface=object("ui");pump(30)
assert(gm.assetFolder=="C:/Game/Personal" and loads==3)
me.activeInterface=nil;pump(30)
assert(gm.assetFolder==wanted and loads==4)
os.getenv=function() return "D:/bad/../SharedAssets/Assets" end
gm.assetFolder="C:/Game/Personal";pump(20);assert(gm.assetFolder=="C:/Game/Personal" and loads==4)
os.getenv=oldEnv
gm.importAssets,gm.import_tv,gm.import_radio=oldAssets,oldTv,oldRadio
gm.assetFolder="C:/Game/SharedAssets"
echo("OK / merged Assets, delayed pictures, both empty playlists after travel, closed widget and private path guards")

local green,red=object("green"),object("red")
local function both(x,y)
    return {ForEach=function(self,fn)
        fn(1,{get=function() return x end})
        fn(2,{get=function() return y end})
    end}
end
gm.posters=both(green,red)
gm.filenames_posters=both(object("green.png"),object("red.png"))
local function poster()
    local o=object("poster_C")
    o.filename=object("green.png");o.dynmat=object("material");o.Custom=true
    o.dynmat.texture=green;o.repaints=0
    o.dynmat.K2_GetTextureParameterValue=a.dynmat.K2_GetTextureParameterValue
    function o:setPoster()
        self.repaints=self.repaints+1
        if not self.denied then self.dynmat.texture=self.filename.name=="red.png" and red or green end
    end
    return o
end
local left,right,stock,denied=poster(),poster(),poster(),poster()
stock.Custom=false;stock.dynmat.texture=red
denied.denied=true;denied.dynmat.texture=nil
actors.poster_C={left,right,stock,denied};actors.poster_c_C=nil
rev=string.rep("d",32)
pump(120)
assert(left.repaints==0 and right.repaints==0 and stock.repaints==0)
assert(denied.repaints==1 and denied.dynmat.texture==nil)
me.activeInterface=object("ui")
left.filename=object("red.png");pump(80)
assert(left.repaints==0)
me.activeInterface=nil;pump(120)
assert(left.repaints==1 and left.dynmat.texture==red and right.repaints==0 and right.dynmat.texture==green)
left.filename=object("green.png");pump(120)
assert(left.repaints==2 and left.dynmat.texture==green and right.repaints==0)
assert(denied.repaints==1)
echo("OK / two posters, opposite changes, one repaint per change, native refusal, stock and UI guard")
do
    local previous=FName
    function FName(s) return s=="tex" and "tex" or object(s) end
    local token=string.rep("a",32)
    local folder="C:/Game/SharedAssets/Assets"
    local body,sequence=nil,0
    os.getenv=function(k)
        if k=="STORYCOOP_ART_V1" then return token end
        if k=="STORYCOOP_ASSETS_V2" then return folder end
    end
    io.open=function(name,mode)
        if name=="sc-art-"..token..".txt" and body then
            return {read=function() return body end,close=function() end}
        end
    end
    gm.assetFolder=folder
    actors.mainPlayer_C={me,guest}
    me.lookAtActor=left;me.activeInterface=nil
    left.Key=object("wallA");right.Key=object("wallB")
    denied.Key=object("wallC");stock.Key=object("wallD")
    local function aim()
        local n=#lines
        media[89]()
        assert(#lines==n+1)
        return assert(lines[#lines]:match("aim ([wp]%x+)"))
    end
    local function send(tag,leaf,expect,role)
        sequence=sequence+1
        local req=string.format("%032x",sequence)
        body="SCA1 "..req.." "..(role or "R").." "..(os.time()+7).." "..tag.." "..leaf
        tick()
        assert(table.concat(lines):find("[StoryPoster] reply "..req.." "..expect,1,true),tostring(lines[#lines]).." #"..sequence)
    end
    local tag=aim()
    assert(#tag==33 and tag:sub(1,1)=="w")
    send(tag,"red.png","ok");tick()
    assert(left.dynmat.texture==red and left.repaints==3 and right.repaints==0)
    send(tag,"green.png","stale")
    tag=aim()
    guest.x=600;send(tag,"green.png","far");guest.x=60
    send(tag,"lost.png","missing")
    right.Key=left.Key;send(tag,"green.png","target");right.Key=object("wallB")
    left.Custom=false;send(tag,"green.png","target");left.Custom=true
    me.activeInterface=object("ui");send(tag,"green.png","busy");me.activeInterface=nil
    send(tag,"green.png","ok","H");assert(left.dynmat.texture==green)
    me.lookAtActor=denied;send(aim(),"red.png","failed");assert(denied.filename.name=="green.png")
    local held=poster()
    held.name="prop_poster_c_C";held.Key=object("held");held.custom=true;held.setTex=held.setPoster
    actors.prop_poster_C={held};actors.prop_poster_c_C={held}
    me.lookAtActor=nil;me.grabbing_actor=held
    tag=aim();assert(tag:sub(1,1)=="p");send(tag,"red.png","ok")
    assert(held.dynmat.texture==red and right.repaints==0)
    folder="C:/Game/GuestCache/df1234567890/Assets";gm.assetFolder=folder
    me.grabbing_actor=nil;me.lookAtActor=right
    tag=aim();send(tag,"red.png","denied");send(tag,"red.png","ok","G")
    assert(right.dynmat.texture==red and left.dynmat.texture==green)
    -- A client paint waiting on the native content gate is not a visible success.
    me.lookAtActor=denied
    send(aim(),"red.png","pending","G")
    assert(denied.filename.name=="red.png" and denied.dynmat.texture==nil)
    me.lookAtActor=nil;FName=previous;os.getenv=oldEnv
    echo("OK / poster Ctrl+Y wall, held, distinct targets, stale, distance, busy, stock, rollback and replica")
end
io.open=oldOpen

-- Actual local handle only. Leave the other body, existing CCD, furniture
-- and unrelated objects occupying an old address alone.
local function grip(name,wasOn)
    local item=object(name)
    local part=object("mesh")
    item.RootComponent=part
    part.BodyInstance={bUseCCD=wasOn}
    function part:IsSimulatingPhysics(bone) assert(bone=="None");return true end
    function part:SetUseCCD(on,bone) assert(bone=="None");self.BodyInstance.bUseCCD=on end
    me.grabbing_actor=item;me.grabbing_component=part
    actors[name]={item};tick()
    return part.BodyInstance
end
local function drop()
    me.grabbing_actor=nil;me.grabbing_component=nil
end
local held=grip("prop_box_C",false)
assert(held.bUseCCD);pump(34);assert(held.bUseCCD)
drop();pump(8);assert(held.bUseCCD);pump(22);assert(not held.bUseCCD)
local original=grip("prop_can_C",true);drop();pump(30);assert(original.bUseCCD)
assert(not grip("prop_atv_C",false).bUseCCD)
assert(not grip("prop_sitCouch_C",false).bUseCCD)
local old=grip("prop_disk_C",false);assert(old.bUseCCD)
local replacement=grip("prop_disk_C",true);drop();pump(40);assert(replacement.bUseCCD)
actors.mainPlayer_C={me}
assert(not grip("prop_box_C",false).bUseCCD)
echo("OK / local held physics body, CCD through release, prior CCD preserved, replacement, solo, seat and ATV excluded")
echo("OK / shared folder refresh after join, closed widget, new revision, invalid marker and private folder")
