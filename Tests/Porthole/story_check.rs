//! Windows CI only. No account, lobby, game client or external connections.
//! A Porthole host and peer run across its in-memory test transport. Actual
//! TCP sockets connect both ends of a second process running MediaRelease.
use porthole_core::{Backend, HostConfig, HostCore, PeerConfig, PeerCore, StateEvent};
use porthole_core::protocol::PortProto;
use porthole_core::transport::memory::{LinkConfig, memory_pair};
use std::time::Duration;
use tokio::time::timeout;

#[tokio::main]
async fn main() {
    let service = 47622u16;
    let host_config = HostConfig {
        own_id: 1,
        backends: vec![Backend {
            host: "127.0.0.1".into(), port: service, exposed_port: service,
            proto: PortProto::Tcp, label: "StoryCoop Assets".into(),
        }],
        ..HostConfig::default()
    };
    let guest_config = PeerConfig {
        auto_approve: true,
        auto_approve_ports: [(PortProto::Tcp, service)].into(),
        remap: [(service, 0)].into(),
        ..PeerConfig::default()
    };
    let (a,b) = memory_pair(LinkConfig {
        latency: Duration::from_millis(12), ..LinkConfig::default()
    });
    let (h, _host) = HostCore::new(a.sender, a.events, host_config);
    let (g, guest) = PeerCore::new(b.sender, b.events, guest_config);
    let mut changes = guest.subscribe();
    tokio::spawn(h.run());
    tokio::spawn(g.run());
    let local = timeout(Duration::from_secs(12), async {
        loop {
            if let StateEvent::PortReady{local,..} = changes.recv().await.unwrap() {
                break local
            }
        }
    }).await.expect("Porthole did not accept the port");
    assert!(local.ip().is_loopback());
    assert_ne!(local.port(), service);
    println!("Porthole host TCP {service}, peer TCP {}, in-memory connection",local.port());
    let mut test = tokio::process::Command::new(std::env::current_dir().unwrap().join("MediaRelease.exe"));
    test.args(["current/StoryCoop.exe","package/StoryCoop.exe"]).arg(local.port().to_string()).kill_on_drop(true);
    let status = timeout(Duration::from_secs(120), test.status()).await.expect("timed out").unwrap();
    assert!(status.success(), "MediaRelease failed");
    println!("OK / Porthole host and peer cores with the candidate Windows release");
}
