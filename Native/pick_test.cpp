#include "storycoop_pick.h"
#include <cassert>
#include <iostream>

int main() {
    using namespace storycoop;
    const auto rows = ParseIndex("SCP1\n0 0123456789abcdef Cover One.png\n1 125834ab90807060 Rug.png\nEND\n");
    assert(rows.size() == 2);
    const auto id = PickId(rows, 0, L"cover ONE.PNG");
    assert(id == 0x0123456789abcdefull);
    assert(PickName(rows, 0, id) == L"Cover One.png");
    assert(PickName(rows, 1, id).empty() && PickName(rows, 0, id + 1).empty());
    assert(!PickId(rows, 0, L"private.png") && !PickId(rows, 1, L"Cover One.png"));
    for (const std::string bad : {"../a.png", "a\\b.png", "a:b.png", ".png", "q.mp4", "x.png.exe", "r\n.png"})
        assert(ParseIndex("SCP1\n1 1234567890abcdef " + bad + "\nEND\n").empty());
    assert(ParseIndex("SCP1\n1 0123456789abcdef a.png\n").empty());
    assert(ParseIndex("SCP1\n1 0123456789abcdef a.png\n2 0123456789abcdef b.png\nEND\n").empty());
    assert(ParseIndex("SCP1\n1 0123456789abcdef a.png\n1 0123456789abcde0 A.PNG\nEND\n").empty());
    assert(ParseIndex("SCP1\n7 0123456789abcdef a.png\nEND\n").empty());
    assert(ParseIndex("SCP1\n0 0123456789abcdef " + std::string(57,'x') + ".png\nEND\n").empty());
    assert(ParseIndex("SCP1\n6 0123456789abcdef " + std::string(56,'x') + ".png\nEND\n").size() == 1);
    std::cout << "OK / shared names, category, collision, truncation, invalid paths, private files and limit\n";
}
