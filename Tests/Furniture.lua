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
guest.parent=sofa;actors.mainPlayer_C={me,guest,pawn()};tick();assert(guest.collides)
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
io.open=oldOpen
echo("OK / shared folder refresh after join, closed widget, new revision, invalid marker and private folder")
