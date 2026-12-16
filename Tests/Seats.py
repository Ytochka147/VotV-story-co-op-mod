"""Run the pinned Multivoid admission logic without UE4 or live connections."""
from pathlib import Path
import subprocess
import sys
import tempfile

root = Path(sys.argv[1]).resolve() / "src/votv-coop"
registry = (root / "include/coop/config/config_registry_rows.inc").read_text()
assert 'CFG_ENUM(net_max_players, "net.max_players", "net", "2", "2|4|8|16", "VOTVCOOP_NET_MAX_PLAYERS",' in registry
net = root / "src/coop/net"
limit = (net / "player_limit.cpp").read_text()
limit = "\n".join(line for line in limit.splitlines() if not line.startswith('#include "'))
src = (net / "session_status.cpp").read_text()
admit = src[src.index("int Session::SeatedPlayers() const"):src.index("int Session::FindPeerSlotForConn(")]

# Stub the registry, logger and socket storage. Compile the actual token parser,
# load callback, seated count and slot allocator from the pinned source checkout.
harness = r"""
#include "coop/player/slot_count.h"
#include <cassert>
#include <cstdio>
#include <atomic>
#include <string>
#define UE_LOGI std::printf
namespace coop::config_registry::rows {
struct Row { const char* defS; };
struct Setting { const Row* row; };
constexpr Row data{"2"};
constexpr Setting net_max_players{&data};
}
namespace coop::config {
std::string value;
void (*reload)();
void Subscribe(config_registry::rows::Setting,void (*callback)()){reload=callback;}
std::string ResolveEnum(config_registry::rows::Setting){return value;}
}
""" + limit + r"""
namespace coop::net {
using players::kMaxPeers;
struct Session {
    std::atomic<uint32_t> peerConns_[kMaxPeers]{};
    std::atomic<uint32_t> peerGenBySlot_[kMaxPeers]{};
    int SeatedPlayers() const;
    int FindFreePeerSlotForClient(bool rejoin);
    int seat(int id,bool returning=false) {
        const int n=FindFreePeerSlotForClient(returning);
        if(n>0){peerConns_[n]=id;peerGenBySlot_[n]=id;}
        return n;
    }
};
""" + admit + r"""
}
int main(){
    using namespace coop;
    config::value="4";
    net::player_limit::Init();
    assert(net::player_limit::Max()==4);
    net::Session room;
    assert(room.SeatedPlayers()==1);
    for(int i=1;i<=3;i++)assert(room.seat(i)==i);
    assert(room.SeatedPlayers()==4 && room.seat(4)==-1);
    room.peerConns_[2]=0;
    assert(room.FindFreePeerSlotForClient(false)!=2);
    room.peerGenBySlot_[2]=0;
    assert(room.seat(4)==2 && room.peerConns_[1]==1 && room.peerConns_[3]==3);
    assert(room.seat(5)==-1);
    room.peerConns_[3]=0;room.peerGenBySlot_[3]=0;
    assert(room.seat(6,true)==3 && room.SeatedPlayers()==4);
    config::value="2";config::reload();
    assert(room.SeatedPlayers()==4 && room.seat(7)==-1);
    net::Session duo;
    assert(duo.seat(1)==1 && duo.seat(2)==-1);
    puts("\nOK / host plus three, fifth refused, teardown, slot reuse, rejoin and duo cap");
}
"""
with tempfile.TemporaryDirectory() as work:
    src = Path(work) / "seats.cpp"
    src.write_text(harness)
    exe = Path(work) / "seats"
    subprocess.run(["g++", "-std=c++20", "-Wall", "-Wextra", "-I", root / "include", src, "-o", exe], check=True)
    subprocess.run([exe], check=True)
