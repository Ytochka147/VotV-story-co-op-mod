#include <cassert>
#include <cstdint>
#include <iostream>

#ifdef STORYCOOP_BG447
#include "ue_wrap/world/media_device.h"
#else
namespace ue_wrap::media_device {
enum class Apply { Done, Waiting, NoSuchTrack };
enum class Kind { None, Tv, Radio };
struct State {
    std::uint64_t track = 0;
    std::int64_t ticks = 0;
    bool playing = false;
    std::uint8_t mode = 0;
    std::int32_t channel = -1;
};
Apply ApplyState(void*, const State&, bool* = nullptr);
}
#endif
namespace ue_wrap::media_device {
Kind kind = Kind::Tv;
Kind KindOf(void*) { return kind; }
constexpr State edit(std::uint64_t id, bool playing, int channel, std::int64_t ticks=0) {
    State s{};
    s.track=id;
    s.playing=playing;
    s.channel=channel;
    s.ticks=ticks;
    return s;
}
State actual{};
Apply result = Apply::Done;
bool readable = true;
int reads = 0;
Apply ApplyState(void*, const State&, bool*) { return result; }
bool Read(void*, State& value) { ++reads; value = actual; return readable; }
}
#include "storycoop_host_edit.h"
#include "storycoop_channels.h"

int main() {
    using namespace ue_wrap::media_device;
    using storycoop::ApplyHostEdit;
    constexpr auto play=edit(42,true,1), pause=edit(42,false,1), channel=edit(0,false,1);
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
    actual = edit(43,true,1);
    assert(next(play) == Apply::Waiting);
    using storycoop::DeferSelection;
    using namespace std::chrono_literals;
    const auto now = storycoop::MediaClock::time_point{} + 12s;
    actual = channel;
    const auto hold = DeferSelection(nullptr, pause, now);
    assert(hold == now + 750ms);
    assert(DeferSelection(nullptr, play, now + 250ms) <= now + 250ms);
    assert(DeferSelection(nullptr, edit(42,false,1,200), now) <= now);
    assert(DeferSelection(nullptr, channel, now) <= now);
    actual = play;
    assert(DeferSelection(nullptr, pause, now) <= now);
    actual = channel;
    readable = false;
    assert(DeferSelection(nullptr, pause, now) <= now);
    readable = true;
    kind = Kind::Radio;
    assert(DeferSelection(nullptr, pause, now) <= now); // TV-shaped packet
    assert(next(play) == Apply::Done);
    // Reproduce Lab4: selected at zero, host read stopped, Play for the
    // same track arrived in the same second. Never confirm the gap.
    constexpr auto start=edit(42,true,-1), selected=edit(42,false,-1);
    actual = {};
    assert(DeferSelection(nullptr, selected, now) == now + 750ms);
    assert(DeferSelection(nullptr, start, now + 250ms) <= now + 250ms);
    actual = selected;
    assert(next(start) == Apply::Waiting);
    assert(next(selected) == Apply::Done); // no Play follows a real selection
    actual = start;
    assert(next(start) == Apply::Done);
    assert(DeferSelection(nullptr, selected, now) <= now);
    assert(next(selected) == Apply::Waiting);
    actual = selected;
    assert(next(selected) == Apply::Done);
    assert(DeferSelection(nullptr, edit(43,false,-1,100), now) <= now);
    assert(DeferSelection(nullptr, edit(43,false,-1), now) == now + 750ms);
    assert(DeferSelection(nullptr, edit(0,false,-1), now) <= now);
    assert(next(edit(99,true,-1)) == Apply::Waiting);
    readable = false;
    assert(next(selected) == Apply::Waiting);
    assert(DeferSelection(nullptr, edit(43,false,-1), now) <= now);
    readable = true;
    result = Apply::NoSuchTrack;
    assert(next(start) == Apply::NoSuchTrack);
    result = Apply::Done;
    kind = Kind::None;
    assert(DeferSelection(nullptr, edit(43,false,-1), now) <= now);
    assert(next(start) == Apply::Done);
    storycoop::ChannelSearch slots;
    assert(slots.Next(-1, 0, false, false) == -1);
    assert(slots.Next(-1, 0, true, true) == -1);
    assert(slots.Next(-1, 0, true, false) == 0);
    assert(slots.Next(-1, 2, true, false) == 2);
    assert(slots.Next(2, 0, true, false) == -1);
    assert(slots.Next(-1, 0, true, false) == -1); // explicit release
    assert(storycoop::ChannelBit(-1)==0 && storycoop::ChannelBit(16)==0);
    storycoop::ChannelSearch full;
    assert(full.Next(-1,65535,true,false) == -1);
    for (int i=0;i<16;++i) assert(full.Next(-1,0,true,false)==i);
    assert(full.Next(-1,0,true,false)==-1);
    assert(storycoop::FinishingPick(selected,start));
    assert(!storycoop::FinishingPick(start,selected));
    assert(!storycoop::FinishingPick(pause,start));
    assert(!storycoop::FinishingPick(selected,edit(43,true,-1)));
    assert(!storycoop::FinishingPick(edit(42,false,-1,100),start));
    assert(!storycoop::ClockAdvanced(-1,3100000));
    assert(!storycoop::ClockAdvanced(5000000,5000000));
    assert(storycoop::ClockAdvanced(5000000,7500000));
    std::cout << "OK / TV slots, late Play on close, real pause and stalled clock rejected\n";
    std::cout << "OK / TV and radio selection at zero, following Play, real pause, missing or stale track, channel and unreadable devices\n";
}
