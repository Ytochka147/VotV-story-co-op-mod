-- b359 sends the inventory profile less frequently than the visible player.
-- Observe the remote character on F5 without changing the level or saving
-- anything here. StoryCoop also requires a successful native save, the exact
-- guest ID and a matching live network position before using this sample.
local function sample()
    local remote, own
    for _,p in ipairs(FindAllOf("mainPlayer_C") or {}) do
        if p and p:IsValid() then
            if p:IsLocallyControlled() then
                if own then return end
                own=true
            else
                if remote or p.bHidden then return end
                local a=p:K2_GetActorLocation()
                remote={x=a.X,y=a.Y,z=a.Z,id=p:GetAddress()}
            end
        end
    end
    if own then return remote end
end
RegisterKeyBind(Key.F5,function()
    ExecuteInGameThread(function()
        local ok,first=pcall(sample)
        if not ok or not first then return end
        ExecuteWithDelay(180,function()
            ExecuteInGameThread(function()
                local good,last=pcall(sample)
                if not good or not last or last.id~=first.id then return end
                if math.abs(first.x-last.x)>.05 or math.abs(first.y-last.y)>.05
                    or math.abs(first.z-last.z)>.1 then return end
                print(string.format("[StoryPosition] still %.5f %.5f %.5f\n",first.x,first.y,first.z))
            end)
        end)
    end)
end)
