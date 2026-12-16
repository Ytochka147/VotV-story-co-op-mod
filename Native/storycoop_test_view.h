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
#include "ue_wrap/core/trace.h"
#include <cmath>
#include <cstdlib>

namespace storycoop {
inline bool ShowTestTarget() {
    wchar_t flag[2] = {};
    size_t count = 0;
    return _wgetenv_s(&count, flag, 2, L"STORYCOOP_TEST_VIEWS") == 0 &&
           count == 2 && flag[0] == L'1';
}
// The standard seat and ATV drills place an unseated observer on a fixed
// side. In the new world that can put a wall or a shelf in front of the lens.
// Check a bounded set of spots on the game thread. Never move a rider.
inline bool ObserverSpot(void* observer, void* subject, const ue_wrap::FVector& focus,
                         float angle, float radius, ue_wrap::FVector& result) {
    namespace T = ue_wrap::trace;
    using ue_wrap::FVector;
    if (!observer || !subject || !std::isfinite(focus.X) || !std::isfinite(focus.Y) ||
        !std::isfinite(focus.Z) || !std::isfinite(angle)) return false;
    constexpr uint8_t ground[] = {0}, obstacles[] = {0, 1, 2, 3}, scenery[] = {0, 1, 3};
    void* skip[] = {subject};
    // Search either side first, then diagonals. Reject stairs with steep
    // faces, other storeys, an occupied standing space and blocked sight.
    constexpr float offsets[] = {0.f, 180.f, 90.f, -90.f, 45.f, -45.f, 135.f, -135.f};
    for (float degrees : offsets) {
        const float a = angle + degrees * 0.01745329252f;
        const float x = focus.X + radius * std::cos(a), y = focus.Y + radius * std::sin(a);
        T::Hit floor{}, block{}, view{};
        if (!T::LineHitForObjects(observer, FVector{x,y,focus.Z+30.f}, FVector{x,y,focus.Z-240.f},
                                 ground, 1, nullptr, 0, &floor) ||
            !floor.blocked || floor.normal.Z < 0.75f || !std::isfinite(floor.point.Z) ||
            floor.point.Z > focus.Z - 30.f) continue;
        const float z = floor.point.Z;
        if (!T::SphereHitForObjects(observer, FVector{x,y,z+42.f}, FVector{x,y,z+150.f},
                                   37.f, obstacles, 4, nullptr, 0, &block) || block.blocked) continue;
        if (!T::SphereHitForObjects(observer, FVector{x,y,z+155.f}, focus,
                                   6.f, scenery, 3, skip, 1, &view) || view.blocked) continue;
        result = FVector{x,y,z+100.f};
        return true;
    }
    return false;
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
