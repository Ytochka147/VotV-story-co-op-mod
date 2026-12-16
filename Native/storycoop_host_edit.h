#pragma once
#include <chrono>

// Included after ue_wrap/world/media_device.h. The client predicts locally.
// The host must wait for the media player before answering that prediction.
namespace storycoop {
using MediaClock = std::chrono::steady_clock;
// Both a radio and a TV can report a new track as stopped at t=0 before
// Play arrives. A radio has no TV channel. Do not infer a device from a
// packet's channel alone, and preserve the original path for other edits.
inline bool PlaybackRequest(void* actor, const ue_wrap::media_device::State& requested) {
    namespace Device = ue_wrap::media_device;
    if (!requested.track) return false;
    const auto kind = Device::KindOf(actor);
    return (kind == Device::Kind::Tv && requested.channel >= 0) ||
           (kind == Device::Kind::Radio && requested.channel == -1);
}

// Delay only a selection, never an explicit pause of the current track.
// A replacement Play bypasses the hold. Without it, honor the stopped state.
inline MediaClock::time_point DeferSelection(void* actor,
        const ue_wrap::media_device::State& requested, MediaClock::time_point now) {
    namespace Device = ue_wrap::media_device;
    if (requested.playing || requested.ticks != 0 || !PlaybackRequest(actor, requested)) return {};
    Device::State current{};
    if (!Device::Read(actor, current) || current.track == requested.track) return {};
    return now + std::chrono::milliseconds(750);
}

inline ue_wrap::media_device::Apply ApplyHostEdit(
        void* actor, const ue_wrap::media_device::State& requested) {
    namespace Device = ue_wrap::media_device;
    using Result = Device::Apply;
    const auto result = Device::ApplyState(actor, requested);
    // Keep unavailable tracks, explicit channel-only edits and the normal
    // opening path on the engine's existing policy and timeout.
    if (result != Result::Done || !PlaybackRequest(actor, requested)) return result;
    Device::State observed{};
    // Play/Pause may have been accepted but still be pending in the decoder.
    // Publishing IsPlaying=false here can pause the client that just pressed Play.
    // Reuse the host's bounded 24-poll queue. A newer edit replaces it.
    if (!Device::Read(actor, observed) || observed.track != requested.track ||
        observed.playing != requested.playing || observed.channel != requested.channel)
        return Result::Waiting;
    return Result::Done;
}
}
