-- StoryCoop 1.3.0. Multivoid owns the seat index, the attachment and the exit.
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

local function observe(state)
    local own,peer=nil,nil
    -- Do not retain UE objects across frames, travel, disconnects or garbage collection.
    for _,p in ipairs(FindAllOf("mainPlayer_C") or {}) do
        if live(p) and not p.bHidden then
            if p:IsLocallyControlled() then
                if own then return end
                own=p
            else
                if peer then return end
                peer=p
            end
        elseif live(p) and p:IsLocallyControlled() then
            if own then return end
            own=p
        end
    end
    if own and peer then
        local parent=peer:GetAttachParentActor()
        if live(parent) and isSeat(class(parent)) then
            keepSeated(peer,parent,state)
            return
        end
    end
    -- Detachment and restoring collision are native responsibilities.
    if state.id then emit("Seat","released") end
    state.id=nil
end

local epoch=0
local function start()
    epoch=epoch+1
    local generation=epoch
    local state={}
    local function step()
        if generation~=epoch then return end
        local ok=pcall(observe,state)
        if not ok and not state.warned then state.warned=true;emit("Seat","read unavailable") end
        ExecuteWithDelay(state.id and 250 or 850,function()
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
local function describe(a,kind)
    local p=a:K2_GetActorLocation()
    local r=a:K2_GetActorRotation()
    local s=a:GetActorScale3D()
    -- Integer millimetres, hundredths of degrees and thousandths of unit scale.
    return string.format("%s %d %d %d %d %d %d %d %d %d %d",kind,
        round(p.X*10),round(p.Y*10),round(p.Z*10),
        round(r.Pitch*100),round(r.Yaw*100),round(r.Roll*100),
        round(s.X*1000),round(s.Y*1000),round(s.Z*1000),a.bHidden and 1 or 0)
end
local function snapshot()
    local me=nil
    for _,p in ipairs(FindAllOf("mainPlayer_C") or {}) do
        if live(p) and p:IsLocallyControlled() then me=p;break end
    end
    if not me then return end
    local seen,rows,skipped={},{},0
    for _,g in ipairs(groups) do
        local found,items=pcall(FindAllOf,g[1])
        if not found then skipped=skipped+1;items={} end
        for _,a in ipairs(items or {}) do
            if live(a) and not seen[a:GetAddress()] then
                seen[a:GetAddress()]=true
                if #rows<400 then
                    local ok,line=pcall(describe,a,g[2])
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
