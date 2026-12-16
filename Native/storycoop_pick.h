#pragma once
#include <cstdint>
#include <cstdlib>
#include <filesystem>
#include <fstream>
#include <string>
#include <string_view>
#include <unordered_set>
#include <vector>

// The index is created locally by the launcher after a successful library
// check. It contains only the seven picker lists, no URLs or paths.
namespace storycoop {
struct Picture {
    int list;
    std::uint64_t id;
    std::wstring name;
};
inline std::wstring Fold(std::wstring text) {
    for (auto& ch : text)
        if (ch >= L'A' && ch <= L'Z') ch = static_cast<wchar_t>(ch + 32);
    return text;
}
inline std::vector<Picture> ParseIndex(std::string_view input) {
    std::vector<Picture> result;
    std::unordered_set<std::uint64_t> ids;
    std::unordered_set<std::wstring> names;
    if (input.size() > 170000 || !input.starts_with("SCP1\n")) return {};
    input.remove_prefix(5);
    while (input != "END\n") {
        const auto end = input.find('\n');
        if (end < 24 || end > 79 || result.size() == 2048) return {};
        const auto row = input.substr(0, end);
        input.remove_prefix(end + 1);
        if (row[0] < '0' || row[0] > '6' || row[1] != ' ' || row[18] != ' ') return {};
        Picture p{row[0] - '0', 0, {}};
        for (char c : row.substr(2, 16)) {
            if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f')) return {};
            p.id = (p.id << 4) | static_cast<std::uint64_t>(c <= '9' ? c - '0' : c - 'a' + 10);
        }
        for (char c : row.substr(19)) {
            if (c < 32 || c > 126 || c == '\\' || c == '/' || c == ':') return {};
            p.name += static_cast<wchar_t>(c);
        }
        const auto folded = Fold(p.name);
        if (!p.id || !folded.ends_with(L".png") || folded[0] == L'.' ||
            folded.find(L"..") != std::wstring::npos || !ids.insert(p.id).second ||
            !names.insert(std::to_wstring(p.list) + folded).second) return {};
        result.push_back(p);
    }
    return result;
}
inline std::vector<Picture> SharedPictures() {
#ifdef _WIN32
    wchar_t file[260]{};
    size_t length = 0;
    if (_wgetenv_s(&length, file, 260, L"STORYCOOP_PICKS_V1") || length < 2 || length > 260) return {};
    std::ifstream in(std::filesystem::path(file), std::ios::binary | std::ios::ate);
    if (!in) return {};
    const std::streamoff size = in.tellg();
    if (size <= 0 || size > 170000) return {};
    std::string bytes(static_cast<size_t>(size), '\0');
    in.seekg(0);
    if (!in.read(bytes.data(), size)) return {};
    in.close();
    return ParseIndex(bytes);
#else
    return {};
#endif
}
inline std::uint64_t PickId(const std::vector<Picture>& rows, int list, const std::wstring& name) {
    const auto key = Fold(name);
    for (const auto& p : rows) if (p.list == list && Fold(p.name) == key) return p.id;
    return 0;
}
inline std::wstring PickName(const std::vector<Picture>& rows, int list, std::uint64_t key) {
    for (const auto& p : rows) if (p.list == list && p.id == key) return p.name;
    return {};
}
} // namespace storycoop
