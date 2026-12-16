#pragma once
// Engine controller headers include the Windows SDK. Do not inject its
// function-like min/max macros into the upstream picture placement code.
#ifndef NOMINMAX
#define NOMINMAX
#endif
// Only included in the laboratory drills. Call on the game thread after
// the relevant action, without changing actor transforms or the verdict.
#include "coop/dev/director/director.h"
#include "coop/player/players_registry.h"
#include "ue_wrap/engine/engine.h"
#include "ue_wrap/engine/engine_pawn.h"
#include <cmath>
#include <cstdlib>

namespace storycoop {
inline bool ShowTestTarget() {
    wchar_t flag[2] = {};
    size_t count = 0;
    return _wgetenv_s(&count, flag, 2, L"STORYCOOP_TEST_VIEWS") == 0 &&
           count == 2 && flag[0] == L'1';
}
inline void FaceTestTarget(void* target) {
    namespace E = ue_wrap::engine;
    if (!target || !ShowTestTarget()) return;
    void* player = coop::players::Registry::Get().Local();
    void* ctrl = player ? E::GetController(player) : nullptr;
    ue_wrap::FVector at{};
    if (!ctrl || !E::TryGetActorLocation(target, at)) return;
    const auto cam = E::GetCameraLocation();
    const float dx = at.X-cam.X, dy = at.Y-cam.Y, dz = at.Z-cam.Z;
    const float d2 = dx*dx + dy*dy + dz*dz;
    if (std::isfinite(d2) && d2 > 1.f)
        E::SetControlRotation(ctrl, coop::director::LookAt(cam, at));
}
}
