-- StoryCoop 1.4.2. Multivoid owns the seat index, the attachment and the exit.
-- Only repair a remote body already attached to actual seating furniture.
-- Never move a pawn, freeze furniture, or change the driver's or passenger's ATV.
local function live(v) return v and v:IsValid() end
local function class(v) return v:GetClass():GetFName():ToString():lower() end
local function emit(kind,s) print("[Story"..kind.."] "..s.."\n") end
local function isSeat(c)
    return c:match("^prop_sit[%w_]*_c$") or c:match("^prop_chair[%w_]*_c$")
        or c:match("^prop_couch[%w_]*_c$") or c:match("^prop_sofa[%w_]*_c$")
        or c:match("^prop_bench[%w_]*_c$")
end

local function repairAnim(body,field)
    local mesh=body[field]
    if not live(mesh) then return false,false end
    local anim=mesh:GetAnimInstance()
    if not live(anim) or type(anim.isOnAtv)~="boolean" then return false,false end
    local restored=anim.isOnAtv==false
    if restored then anim.isOnAtv=true end
    return anim.isOnAtv==true,restored
end

local function keepSeated(body,seat,state)
    local id=seat:GetAddress()
    local p=seat:K2_GetActorLocation()
    if id~=state.id then
        state.id=id
        state.x,state.y,state.z=p.X,p.Y,p.Z
        state.n=0
        state.max=0
    end
    local distance=math.sqrt((p.X-state.x)^2+(p.Y-state.y)^2+(p.Z-state.z)^2)
    state.max=math.max(distance,state.max)
    local function collisionState()
        local ok,value=pcall(function() return body:GetActorEnableCollision() end)
        if ok and type(value)=="boolean" then return value end
        local good,enabled=pcall(function() return body.RootComponent:IsCollisionEnabled() end)
        if good and type(enabled)=="boolean" then return enabled end
        return nil
    end
    local collision=collisionState()
    if collision==true or (state.n==0 and collision==nil) then
        local success=pcall(function() body:SetActorEnableCollision(false) end)
        collision=collisionState()
        if success and collision==false then emit("Seat","collision repaired") end
    end
    local pose=false
    for _,field in ipairs({"mesh_playerVisible","Mesh"}) do
        local good,active,restored=pcall(repairAnim,body,field)
        if good and active then
            pose=true
            if restored then emit("Seat","pose repaired") end
        end
    end
    state.n=state.n+1
    if state.n==1 or state.n%8==0 then
        emit("Seat",string.format("check %s samples=%d pose=%d collision=%d drift_mm=%d",
            class(seat),state.n,pose and 1 or 0,collision==nil and 2 or (collision and 1 or 0),
            math.floor(state.max*10+.5)))
    end
end

-- Use the engine's continuous collision detection on the movable body the
-- local physics handle actually holds. Keep it through the first seconds of
-- a fall. No level Z threshold, teleports, wake calls or collision overrides.
local function protectDrop(me,state)
    local a,part=me.grabbing_actor,me.grabbing_component
    if not live(a) or not live(part) or a.bHidden then return end
    local kind=class(a)
    if not kind:match("^prop_[%w_]+_c$") or isSeat(kind) or kind:find("atv",1,true) then return end
    if live(a:GetAttachParentActor()) or not live(a.RootComponent) then return end
    local addr=part:GetAddress()
    if addr~=a.RootComponent:GetAddress() or not part:IsSimulatingPhysics(FName("None")) then return end
    local key=tostring(a:GetAddress()).."/"..tostring(addr).."/"..a:GetFName():ToString()
    local saved=state.flying[key]
    if saved then saved.ttl=24;return end
    if state.nFlying>=16 or part.BodyInstance.bUseCCD~=false then return end
    local record={ttl=24,cls=a:GetClass():GetFName():ToString(),actor=a:GetAddress(),component=addr}
    part:SetUseCCD(true,FName("None"))
    if part.BodyInstance.bUseCCD==true then
        state.flying[key]=record
        state.nFlying=state.nFlying+1
        if not state.ccd then emit("Physics","continuous collision on grabbed body");state.ccd=true end
    end
end
local function restoreDrop(key,record)
    -- Re-resolve the exact same instance. No UE reference is kept in a timer.
    for _,a in ipairs(FindAllOf(record.cls) or {}) do
        if live(a) and a:GetAddress()==record.actor and live(a.RootComponent) then
            local part=a.RootComponent
            local addr=part:GetAddress()
            if addr==record.component and key==tostring(record.actor).."/"..tostring(addr).."/"..a:GetFName():ToString() then
                if part.BodyInstance.bUseCCD==true then part:SetUseCCD(false,FName("None")) end
                return
            end
        end
    end
end
local function releaseDrops(state)
    for key,record in pairs(state.flying) do
        record.ttl=record.ttl-1
        if record.ttl<=0 then
            pcall(restoreDrop,key,record)
            state.flying[key]=nil
            state.nFlying=state.nFlying-1
        end
    end
end
local function observe(state)
    local own,remote=nil,{}
    -- Keep actor references for this frame only. Avoid touching incomplete
    -- worlds with more than one local pawn during a level transition.
    for _,p in ipairs(FindAllOf("mainPlayer_C") or {}) do
        if live(p) then
            if p:IsLocallyControlled() then
                if own then return end
                own=p
            elseif not p.bHidden then
                remote[#remote+1]=p
            end
        end
    end
    local previous,current=state.seats or {},{}
    if own and #remote>0 then
        pcall(protectDrop,own,state)
        for _,peer in ipairs(remote) do
            -- A passenger and a seated guest may be present simultaneously.
            -- One disappearing actor must not interrupt another chair.
            pcall(function()
                local id=peer:GetAddress()
                if not id or current[id] then return end
                local parent=peer:GetAttachParentActor()
                if live(parent) and isSeat(class(parent)) then
                    local sample=previous[id] or {}
                    keepSeated(peer,parent,sample)
                    current[id]=sample
                end
            end)
        end
    end
    -- The game restores collision only after the actual detachment.
    for id in pairs(previous) do
        if not current[id] then emit("Seat","released") end
    end
    state.seats=current
    state.anySeated=next(current)~=nil
end

local watchPictures
-- A launcher revision changes after a verified transfer or a local addition. Wait until
-- the active level has the shared folder and no device menu is being edited.
local function normalFolder(value)
    if not value then return "" end
    return (type(value)=="string" and value or value:ToString()):gsub("\\","/"):lower():gsub("/+$","")
end
local function sharedRoot(path)
    return path:match("/sharedassets/assets$") or path:match("/guestcache/%x+/assets$")
        or path:match("/guestcache/%x+/%x+%-?%d*/assets$")
end
local function localCatalog()
    -- This is a local launch argument only. No path is taken from a network
    -- packet, a file in Assets, a command in chat, or a persisted game setting.
    if not os or not os.getenv then return end
    local ok,path=pcall(os.getenv,"STORYCOOP_ASSETS_V2")
    if not ok or not path then return end
    local name=normalFolder(path)
    if name:match("^%a:/") and not name:find("/%.%./") and sharedRoot(name) then return path end
end
local function activeMode(me)
    local gm=FindFirstOf("mainGamemode_C")
    -- During travel the first object can still be the menu's old gamemode.
    local ok,world=pcall(function() return me:GetWorld() end)
    if ok and live(world) then
        local got,mode=pcall(function() return world.AuthorityGameMode end)
        if got and live(mode) and class(mode)=="maingamemode_c" then return mode end
    end
    return gm
end
local function arraySize(gm,field)
    local list=gm[field]
    if not list then return 0 end
    local n=0
    list:ForEach(function() n=n+1 end)
    return n
end
local function enough(gm,field,n)
    if not n or n==0 then return true end
    local ok,actual=pcall(arraySize,gm,field)
    return ok and actual>=n
end
local function refreshContent(state)
    if not io or not io.open then return end
    state.refreshIn=(state.refreshIn or 0)-1
    if state.refreshIn>0 then return end
    state.refreshIn=(state.anySeated or state.nFlying>0) and 6 or 2
    local requested=localCatalog()
    local f=io.open("StoryCoop.media","rb")
    if not f and requested then
        local dir=requested:gsub("\\","/")
        local p=normalFolder(dir):find("/guestcache/",1,true) or normalFolder(dir):find("/sharedassets/",1,true)
        if p then f=io.open(dir:sub(1,p).."Game/VotV/Binaries/Win64/StoryCoop.media","rb") end
    end
    if not f then return end
    local stamp=f:read(33)
    f:close()
    if not stamp or #stamp~=32 or not stamp:match("^%x+$") then return end
    local me
    for _,p in ipairs(FindAllOf("mainPlayer_C") or {}) do
        if live(p) and p:IsLocallyControlled() then me=p;break end
    end
    if not me or live(me.activeInterface) then return end
    local gm=activeMode(me)
    if not live(gm) then return end
    local folder=normalFolder(gm.assetFolder)
    if requested and folder~=normalFolder(requested) then
        -- A late setSettings may restore an empty or private folder. Only fix
        -- this world instance, never the player's saved customAssetFolder.
        pcall(function() gm.assetFolder=requested end)
        folder=normalFolder(gm.assetFolder)
        state.seen=nil
        if folder~=normalFolder(requested) then
            if not state.badFolder then emit("Media","incomplete folder");state.badFolder=true end
            return
        end
        state.badFolder=false
    end
    local merged=sharedRoot(folder)
    if not (merged or folder:match("/sharedassets$") or folder:match("/guestcache/%x+/%x+%-?%d*$")) then return end
    local key=stamp.."@"..tostring(gm:GetAddress()).."@"..folder
    if state.seen~=key then
        state.seen=key
        state.attempts,state.cooldown,state.recheck=0,0,0
        state.radio,state.tv,state.pics=false,false,false
        state.paint={}
        state.cursor=0
        return
    end
    local counts=stamp:sub(1,8)=="5c142fff"
    local tv=counts and tonumber(stamp:sub(9,12),16) or 0
    local radio=counts and tonumber(stamp:sub(13,16),16) or 0
    local posters=counts and merged and tonumber(stamp:sub(17,20),16) or 0
    local mask=counts and merged and tonumber(stamp:sub(21,22),16) or 0
    local function pictures()
        if not (enough(gm,"filenames_posters",posters) and enough(gm,"posters",posters)) then return false end
        if mask==0 then return true end
        for i,k in ipairs({"rugs","flags","pics_H","pics_S","pics_v","pics_t"}) do
            if math.floor(mask/2^(i-1))%2==1 and not enough(gm,k,1) then return false end
        end
        return true
    end
    if merged and state.radio and state.tv and state.pics then
        state.recheck=state.recheck+1
        if state.recheck>=4 then
            -- A completed level join can empty the arrays without replacing the gamemode.
            state.recheck=0
            state.radio=enough(gm,"radioLinks_offlin",radio)
            state.tv=enough(gm,"tvVids",tv)
            state.pics=pictures()
            if not (state.radio and state.tv and state.pics) then state.attempts=0 end
        end
    end
    if merged and state.attempts>=4 and not (state.radio and state.tv and state.pics) then
        state.cooldown=state.cooldown+1
        if state.cooldown>=12 then state.attempts=0;state.cooldown=0 end
    end
    if state.attempts<4 and not (state.radio and state.tv and state.pics) then
        state.attempts=state.attempts+1
        local function attempt(run)
            local ok,ready=pcall(run)
            return ok and ready==true
        end
        -- Bulk asset import can clear device lists. Import it first and then
        -- check each device independently, including after a later picture retry.
        if not state.pics then
            state.pics=attempt(function() gm:importAssets();return pictures() end)
            if state.radio then state.radio=enough(gm,"radioLinks_offlin",radio) end
            if state.tv then state.tv=enough(gm,"tvVids",tv) end
        end
        state.radio=state.radio or attempt(function()
            gm:import_radio()
            return enough(gm,"radioLinks_offlin",radio)
        end)
        state.tv=state.tv or attempt(function()
            gm:import_tv()
            return enough(gm,"tvVids",tv)
        end)
        if state.radio and state.tv and state.pics then
            emit("Media","lists refreshed")
        elseif state.attempts==4 then
            emit("Media","incomplete "..(state.radio and "" or "radio ")..(state.tv and "" or "tv ")..(state.pics and "" or "pictures"))
        end
    end
    if state.pics and watchPictures then watchPictures(state) end
end

-- Ctrl+Y targets one custom poster. Never use enumeration indices or a nearest
-- wall as a network identity. The second token is the observed previous name.
local function fingerprint(s)
    local a,b=5381,2166136261
    for i=1,#s do
        local v=s:byte(i)
        a=(a*33+v)%4294967296
        b=(b*65599+v)%4294967296
    end
    return string.format("%08x%08x",a,b)
end
local function posterKey(obj)
    if not live(obj) or obj.bHidden then return end
    local c=class(obj)
    local wall=c=="poster_c" or c=="poster_c_c"
    local prop=c=="prop_poster_c" or c=="prop_poster_c_c"
    if not ((wall and obj.Custom==true) or (prop and obj.custom==true)) then return end
    local k=obj.Key:ToString():lower()
    if k=="" or k=="none" then return end
    return (wall and "w" or "p")..fingerprint(c.."/"..k)
end
local function closeTo(p,a)
    local x,y=p:K2_GetActorLocation(),a:K2_GetActorLocation()
    return (x.X-y.X)^2+(x.Y-y.Y)^2+(x.Z-y.Z)^2<=350^2
end
local function aim(p)
    for _,field in ipairs({"lookAtActor","grabbing_actor","holding_actor"}) do
        local ok,tag=pcall(function()
            local a=p[field]
            local id=posterKey(a)
            if id and closeTo(p,a) then return id..fingerprint(a.filename:ToString():lower()) end
        end)
        if ok and tag then emit("Poster","aim "..tag);return end
    end
end
local picture
local function paintPoster(folder,role,tag,leaf)
    local host=normalFolder(folder):match("/sharedassets/assets$")
    if (role=="G")==(host~=nil) then return "denied" end
    local own,others=nil,{}
    for _,p in ipairs(FindAllOf("mainPlayer_C") or {}) do
        if live(p) then
            if p:IsLocallyControlled() then
                if own then return "busy" end
                own=p
            elseif not p.bHidden then others[#others+1]=p end
        end
    end
    if not own or #others==0 then return "closed" end
    if live(own.activeInterface) then return "busy" end
    local gm=activeMode(own)
    if not live(gm) or normalFolder(gm.assetFolder)~=normalFolder(folder) then return "missing" end
    local wall=tag:sub(1,1)=="w"
    local classes=wall and {"poster_C","poster_c_C"} or {"prop_poster_C","prop_poster_c_C"}
    local actor
    for _,name in ipairs(classes) do
        local ok,list=pcall(FindAllOf,name)
        if ok then for _,obj in ipairs(list or {}) do
            local valid,key=pcall(posterKey,obj)
            if valid and key==tag:sub(1,17) then
                if actor and actor:GetAddress()~=obj:GetAddress() then return "target" end
                actor=obj
            end
        end end
    end
    if not actor then return "target" end
    if role=="H" and not closeTo(own,actor) then return "far" end
    if role=="R" then
        local near=false
        for _,peer in ipairs(others) do if closeTo(peer,actor) then near=true end end
        if not near then return "far" end
    end
    local old=actor.filename:ToString()
    local want=leaf:lower()
    local same=old:lower()==want
    if fingerprint(old:lower())~=tag:sub(18) and not (role=="G" and same) then return "stale" end
    local idx,value,texture
    gm.filenames_posters:ForEach(function(i,p)
        local n=p:get():ToString()
        if n:lower()==want then idx=i;value=n end
    end)
    if not idx then return "missing" end
    gm.posters:ForEach(function(i,p) if i==idx and live(p:get()) then texture=p:get():GetAddress() end end)
    if not texture then return "missing" end
    -- Call the game's paint function so the native content policy still
    -- decides what may be displayed. Never assign a material or a texture.
    local function apply(n)
        actor.filename=FName(n)
        if wall then actor:setPoster() else actor:setTex() end
        return actor.filename:ToString():lower()==n:lower()
    end
    local function material()
        if not live(actor.dynmat) then return end
        local actual=actor.dynmat:K2_GetTextureParameterValue(FName("tex"))
        if live(actual) then return actual:GetAddress() end
    end
    local ok,done=pcall(function()
        local before=material()
        if same and before==texture then return "ok" end
        if not apply(value) then return end
        local after=material()
        if after==texture then return "ok" end
        if not host then
            -- The client may display Multivoid's own approved alias. While
            -- waiting for it, keep the requested name for the native retry.
            if after and (same or after~=before) and picture(actor,"poster",{})==4 then return "ok" end
            return "pending"
        end
    end)
    if ok and done then return done end
    pcall(apply,old)
    return "failed"
end
local lastArt
local function posterTick()
    if not os or not os.getenv or not io or not io.open then return end
    local token=os.getenv("STORYCOOP_ART_V1")
    if not token or #token~=32 or not token:match("^%x+$") then return end
    local folder=localCatalog()
    if not folder then return end
    local file="sc-art-"..token..".txt"
    local f=io.open(file,"rb")
    if not f then
        local dir=folder:gsub("\\","/")
        local i=normalFolder(dir):find("/guestcache/",1,true) or normalFolder(dir):find("/sharedassets/",1,true)
        if i then f=io.open(dir:sub(1,i).."Game/VotV/Binaries/Win64/"..file,"rb") end
    end
    if not f then return end
    local line=f:read(256)
    f:close()
    if not line or #line==256 then return end
    local id,role,expires,tag,name=line:match("^SCA1 (%x+) ([HRG]) (%d+) ([wp]%x+) ([ -~]+)$")
    if not id or #id~=32 or id==lastArt or #tag~=33 or #name>60 or
        not name:lower():match("%.png$") or name:find("[/\\:]") then return end
    lastArt=id
    local now=os.time()
    if tonumber(expires)<now or tonumber(expires)>now+10 then return end
    local ok,status=pcall(paintPoster,folder,role,tag,name)
    emit("Poster","reply "..id.." "..(ok and status or "failed"))
end

local epoch=0
local function start()
    epoch=epoch+1
    local generation=epoch
    local state={flying={},nFlying=0}
    local function step()
        if generation~=epoch then return end
        releaseDrops(state)
        pcall(refreshContent,state)
        pcall(posterTick)
        local ok=pcall(observe,state)
        if not ok and not state.warned then state.warned=true;emit("Seat","read unavailable") end
        ExecuteWithDelay((state.anySeated or state.nFlying>0) and 250 or 850,function()
            if generation==epoch then ExecuteInGameThread(step) end
        end)
    end
    ExecuteWithDelay(3000,function() ExecuteInGameThread(step) end)
end
RegisterLoadMapPostHook(start)
start()

-- Explicit Ctrl+F8. No paths, identifiers, texture names, image bytes or player locations.
local groups={
    {"poster_C","poster"},{"poster_c_C","poster"},{"poster_treehouse_C","poster"},
    {"rug_C","rug"},{"rug_c_C","rug"},{"sticker_C","sticker"},
    {"prop_picture_h_C","frame"},{"prop_picture_v_C","frame"},
    {"prop_picture_s_C","frame"},{"prop_picture_t_C","frame"},
    {"prop_flag_C","flag"},{"xmaslight_C","lights"},{"candle_C","candle"},{"faucet_C","faucet"},
    {"customWall_C","wall"},{"customWall_unfinished_C","wall"},
    {"customWall_wetConcrete_C","wall"},{"customWall_rad_C","wall"}
}
local function round(x)
    assert(x==x and math.abs(x)<100000000)
    return x>=0 and math.floor(x+.5) or math.ceil(x-.5)
end
-- Read the active material and compare against this client's actual gamemode catalog.
-- 0 other/stock, 1 no texture, 2 not in catalog, 3 local slot, 4 remote slot, 5 unreadable, 6 wrong local slot.
local fields={
    poster={"posters","filenames_posters"},rug={"rugs","filenames_rugs"},flag={"flags","filenames_flags"},
    prop_picture_h_c={"pics_H","filenames_picsH"},prop_picture_v_c={"pics_v","filenames_picsV"},
    prop_picture_s_c={"pics_S","filenames_picsS"},prop_picture_t_c={"pics_t","filenames_picsT"}
}
picture=function(a,kind,cache)
    local pair=fields[kind=="frame" and class(a) or kind]
    if not pair then return 0 end
    if kind=="poster" and a.Custom==false or kind=="rug" and a.custom==false then return 0 end
    if not live(a.dynmat) then return 1 end
    local actual=a.dynmat:K2_GetTextureParameterValue(FName("tex"))
    if not live(actual) then return 1 end
    local list=cache[pair[1]]
    if not list then
        local gm=FindFirstOf("mainGamemode_C")
        if not live(gm) then return 5 end
        local names={}
        gm[pair[2]]:ForEach(function(i,p) names[i]=p:get():ToString():lower() end)
        list={}
        gm[pair[1]]:ForEach(function(i,p)
            local tex=p:get()
            if live(tex) then list[tex:GetAddress()]=names[i] end
        end)
        cache[pair[1]]=list
    end
    local name=list[actual:GetAddress()]
    if not name then return 2 end
    if #name==19 and name:match("^mv_%x+$") then return 4 end
    local want=a.filename:ToString():lower()
    if name==want then return 3 end
    return 6
end
-- Only the game's paint calls go through Multivoid's picture policy. Do not write
-- a texture, a filename, a saved index or any of the peer's object references.
-- Look at one family per pass. The native change notification remains immediate.
local painted={
    {"poster_C","poster","setPoster"},{"rug_C","rug","setSkin"},
    {"poster_c_C","poster","setPoster"},{"prop_flag_C","flag","setTex"},
    {"prop_picture_h_C","frame","upd"},{"prop_picture_v_C","frame","upd"},
    {"prop_picture_s_C","frame","upd"},{"prop_picture_t_C","frame","upd"},
    {"rug_c_C","rug","setSkin"}
}
watchPictures=function(state)
    state.cursor=state.cursor%#painted+1
    local group=painted[state.cursor]
    local ok,actors=pcall(FindAllOf,group[1])
    if not ok then return end
    local before=state.paint[group[1]] or {}
    local after,cache={},{}
    local requests=0
    local function consider(a)
        if not live(a) or a.bHidden or not live(a.dynmat) then return end
        if group[2]=="poster" and a.Custom~=true or group[2]=="rug" and a.custom~=true then return end
        local name=a.filename:ToString():lower()
        if name=="" or name=="none" or name:match("^mv_") then return end
        local id=a:GetAddress()
        local old=before[id]
        after[id]=name
        if old==name then return end
        local slot=picture(a,group[2],cache)
        if slot==3 or (slot==4 and not old) then return end
        if requests>=8 then after[id]=old;return end
        requests=requests+1
        -- A fresh filename can be visible before the image has landed.
        -- An unapproved picture stays hidden under the native gate.
        a[group[3]](a)
    end
    for i,a in ipairs(actors or {}) do
        if i>400 then break end
        pcall(consider,a)
    end
    state.paint[group[1]]=after
end
local function describe(a,kind,cache)
    local p=a:K2_GetActorLocation()
    local r=a:K2_GetActorRotation()
    local s=a:GetActorScale3D()
    -- Integer millimetres, hundredths of degrees and thousandths of unit scale.
    local ok,t=pcall(picture,a,kind,cache)
    return string.format("%s %d %d %d %d %d %d %d %d %d %d %d",kind,
        round(p.X*10),round(p.Y*10),round(p.Z*10),
        round(r.Pitch*100),round(r.Yaw*100),round(r.Roll*100),
        round(s.X*1000),round(s.Y*1000),round(s.Z*1000),a.bHidden and 1 or 0,ok and t or 5)
end
local function snapshot()
    local me=nil
    for _,p in ipairs(FindAllOf("mainPlayer_C") or {}) do
        if live(p) and p:IsLocallyControlled() then me=p;break end
    end
    if not me then return end
    local seen,rows,skipped,cache={},{},0,{}
    for _,g in ipairs(groups) do
        local found,items=pcall(FindAllOf,g[1])
        if not found then skipped=skipped+1;items={} end
        for _,a in ipairs(items or {}) do
            if live(a) and not seen[a:GetAddress()] then
                seen[a:GetAddress()]=true
                if #rows<400 then
                    local ok,line=pcall(describe,a,g[2],cache)
                    if ok then rows[#rows+1]=line else skipped=skipped+1 end
                else skipped=skipped+1 end
            end
        end
    end
    emit("Decor","BEGIN "..#rows.." "..skipped)
    for _,line in ipairs(rows) do emit("Decor",line) end
    emit("Decor","END")
end
RegisterKeyBind(Key.F8,{ModifierKey.CONTROL},function()
    ExecuteInGameThread(function()
        if not pcall(snapshot) then emit("Decor","ERROR") end
    end)
end)
emit("Seat","active")

-- Device-specific request only. No URLs, asset paths or clipboard contents go to UE4SS.log.
local function request(browser)
    for _,p in ipairs(FindAllOf("mainPlayer_C") or {}) do
        if live(p) and p:IsLocallyControlled() then
            if browser then emit("Media","library");return end
            local w=p.activeInterface
            if not live(w) then aim(p);return end
            local c=class(w)
            if (c=="ui_tvinterface_c" or c=="ui_radiointerface_c") and live(w.radio) then
                emit("Media",c=="ui_tvinterface_c" and "tv" or "radio")
            end
            return
        end
    end
end
local function hot(key,browser)
    RegisterKeyBind(key,{ModifierKey.CONTROL},function()
        ExecuteInGameThread(function() pcall(request,browser) end)
    end)
end
hot(Key.Y,false)
hot(Key.F9,true)
