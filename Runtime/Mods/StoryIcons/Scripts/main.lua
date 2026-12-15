-- VotV 0.9.0n, UE4SS. Run locally on the host and each guest.
-- The world can be playable while propProcessor is still rendering the catalog.
-- The rows created at that point keep their placeholder brush until regenerated.
local function log(s) print("[StoryIcons] "..s.."\n") end
local function live(o) return o and o:IsValid() end
local generation=0
local function missing(rows)
    local count=0
    rows:ForEach(function(_,entry)
        local row=entry:get()
        if live(row) and live(row.img_prop) then
            local m=row.img_prop:GetDynamicMaterial()
            if not live(m) or not live(m:K2_GetTextureParameterValue(FName("tex"))) then
                count=count+1
            end
        end
    end)
    return count
end
local function visit(state)
    local gm=FindFirstOf("mainGamemode_C")
    if not live(gm) then
        state.absent=state.absent+1
        return state.absent<12
    end
    local pp=gm.propRenderer
    if not live(pp) then return true end
    local total=pp.propsNames_len
    if total<=0 or pp.fins<3 or #pp.toTex<total or #pp.Names<total or #gm.prop_volumes<total then
        if not state.loading then log("waiting for local item catalog") end
        state.loading=true
        return true
    end
    local inv=gm.propInventory
    if not live(inv) then return true end
    if state.ready==0 then log("catalog ready, items="..total) end
    state.ready=state.ready+1
    if inv:IsVisible() and (#inv.slots_prop>0 or #inv.slots_player>0) then
        local n=missing(inv.slots_prop)
        if (n>0 or (state.loading and #inv.slots_player>0)) and state.rebuilt==0 then
            state.rebuilt=1
            -- The same rebuild as the inventory's own refresh. Do not reopen
            -- a container or touch replicated inventory, item actors or saves.
            inv:gen()
            inv:upd_equipment()
            log("rebuilt open inventory, missing before="..n..", after="..missing(inv.slots_prop))
        end
    end
    return state.ready<2
end
local function start()
    generation=generation+1
    local token=generation
    local state={absent=0,ready=0,rebuilt=0,loading=false,attempt=0}
    local function tick()
        if generation~=token then return end
        state.attempt=state.attempt+1
        local ok,again=pcall(visit,state)
        if not ok then log("refresh skipped: "..tostring(again)) return end
        if again and state.attempt<360 then
            ExecuteWithDelay(1800,function() ExecuteInGameThread(tick) end)
        end
    end
    ExecuteWithDelay(2500,function() ExecuteInGameThread(tick) end)
end
RegisterLoadMapPostHook(start)
start()
log("active")
