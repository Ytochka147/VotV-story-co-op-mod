#include <cassert>
#include <cstdint>
#include <iostream>

namespace ue_wrap::media_device {
enum class Apply { Done, Waiting, NoSuchTrack };
enum class Kind { Tv, Radio };
Kind kind = Kind::Tv;
Kind KindOf(void*) { return kind; }
struct State { std::uint64_t track; bool playing; int channel; std::int64_t ticks = 0; };
State actual{};
Apply result = Apply::Done;
bool readable = true;
int reads = 0;
Apply ApplyState(void*, const State&) { return result; }
bool Read(void*, State& value) { ++reads; value = actual; return readable; }
}
#include "storycoop_host_edit.h"

int main() {
    using namespace ue_wrap::media_device;
    using storycoop::ApplyHostEdit;
    constexpr State play{42, true, 1}, pause{42, false, 1}, channel{0, false, 1};
    auto next = [](State wanted){ return ApplyHostEdit(nullptr, wanted); };
    assert(next(channel) == Apply::Done && reads == 0);
    result = Apply::Waiting;
    assert(next(play) == Apply::Waiting && reads == 0);
    result = Apply::NoSuchTrack;
    assert(next(play) == Apply::NoSuchTrack && reads == 0);
    // Recorded order: opening, selected track at t=0 still stopped, then a later poll.
    result = Apply::Done;
    actual = pause;
    assert(next(play) == Apply::Waiting);
    assert(next(pause) == Apply::Done);
    actual = play;
    assert(next(play) == Apply::Done && next(pause) == Apply::Waiting);
    readable = false;
    assert(next(play) == Apply::Waiting);
    readable = true;
    actual.channel = 2;
    assert(next(play) == Apply::Waiting);
    actual = {43, true, 1};
    assert(next(play) == Apply::Waiting);
    using storycoop::DeferSelection;
    using namespace std::chrono_literals;
    const auto now = storycoop::MediaClock::time_point{} + 12s;
    actual = channel;
    const auto hold = DeferSelection(nullptr, pause, now);
    assert(hold == now + 750ms);
    assert(DeferSelection(nullptr, play, now + 250ms) <= now + 250ms);
    assert(DeferSelection(nullptr, {42, false, 1, 200}, now) <= now);
    assert(DeferSelection(nullptr, channel, now) <= now);
    actual = play;
    assert(DeferSelection(nullptr, pause, now) <= now);
    actual = channel;
    readable = false;
    assert(DeferSelection(nullptr, pause, now) <= now);
    readable = true;
    kind = Kind::Radio;
    assert(DeferSelection(nullptr, pause, now) <= now);
    assert(next(play) == Apply::Done);
    actual = {42, true, -1};
    assert(next({42, true, -1}) == Apply::Done);
    std::cout << "OK / channel, missing track, pending, stop, late Play, unreadable, stale track, zero-time TV selection, real pause and unchanged radio\n";
}
