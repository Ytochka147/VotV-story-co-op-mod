#pragma once
#include <cstdint>

namespace storycoop {
// Channel 0 is a usable slot. A negative channel means "none". Let the
// engine own reservations, even when our inventory of powered TVs is stale.
inline uint32_t ChannelBit(int channel) {
    return channel >= 0 && channel < 16 ? uint32_t{1} << channel : 0u;
}

struct ChannelSearch {
    uint32_t tried = 0;
    bool configured = false;
    int Next(int current, uint32_t used, bool powered, bool editing) {
        if (current >= 0) configured = true;
        if (configured || editing || !powered || current != -1) return -1;
        for (int i = 0; i < 16; ++i) {
            if ((used | tried) & ChannelBit(i)) continue;
            tried |= ChannelBit(i);
            return i;
        }
        return -1;
    }
};

// A player can close the picker between selection at time zero and the
// game's Play notification. Only finish the same pick during that window.
template<class State>
bool FinishingPick(const State& seen, const State& read) {
    return seen.track != 0 && seen.track == read.track && seen.channel == read.channel &&
           !seen.playing && seen.ticks == 0 && read.playing;
}

inline bool ClockAdvanced(int64_t start, int64_t end) {
    return start >= 0 && end > start && end - start >= 2500000;
}
}
