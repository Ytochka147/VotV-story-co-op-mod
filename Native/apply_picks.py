"""Add an opt-in shared-catalog request to pinned bg447. The native picker,
host reach, rate, target, content policy, paint and transfer checks still run."""
from pathlib import Path
import shutil
import subprocess
import sys

root = Path(sys.argv[1]).resolve(strict=True)
pin = "fc6fc47b370f1988a3d7e1c873cb037d824e0ca0"
if subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=root, text=True).strip() != pin:
    raise SystemExit("Unexpected base")
source = root / "src/votv-coop/src/coop/object_content/kinds/custom_picture_names.cpp"
header = source.with_name("storycoop_pick.h")
if header.exists():
    raise SystemExit("Use a fresh checkout")
src = source.read_text(encoding="utf-8")

def change(old, new):
    global src
    if src.count(old) != 1:
        raise SystemExit("Unexpected picker source: " + old)
    src = src.replace(old, new)

change('#include "custom_picture_detail.h"', '''#include "custom_picture_detail.h"
#include "coop/content_policy/policy.h"
#include "storycoop_pick.h"''')
change('enum class Pick : uint8_t { Host, Own, Gone };', '''constexpr uint8_t kOpShared = 3;
enum class Pick : uint8_t { Host, Own, Gone, Shared };''')
change('    if (!CPN::names::ParseMvName(name, prefix)) return Pick::Own;', '''    if (!CPN::names::ParseMvName(name, prefix)) {
        PP::Piece pieceKind = PP::Piece::Poster;
        names::List category = names::List::Posters;
        if (!coop::content_policy::MayShow(coop::content_policy::Kind::Pictures) ||
            !coop::content_policy::MayFetch(coop::content_policy::Kind::Pictures) ||
            !PP::PieceOf(piece, pieceKind) || !PP::ListOf(piece, pieceKind, category)) return Pick::Own;
        prefix = storycoop::PickId(storycoop::SharedPictures(), static_cast<int>(category), name);
        return prefix ? Pick::Shared : Pick::Own;
    }''')
change('    if (pick != Pick::Host) {', '    if (pick != Pick::Host && pick != Pick::Shared) {')
change('static_cast<char>(clear ? kOpClear : kOpShow);',
       'static_cast<char>(clear ? kOpClear : pick == Pick::Shared ? kOpShared : kOpShow);')
# Validate *only* at the existing family judge and apply sites. Normal op 1/2
# and incoming prop records retain all upstream checks.
change('    return ResolveRequest(req, listed, list, host::Rows(), want);', '''    if (static_cast<uint8_t>(req.verb[0]) == kOpShared) {
        want.clear();
        if (!listed) return Tally::FitFamilyRule;
        for (size_t i = 1 + kPrefixBytes; i < sizeof(req.verb); ++i)
            if (req.verb[i] != 0) return Tally::FitFamilyArg;
        const auto key = PrefixOfVerb(req.verb + 1);
        const auto entry = storycoop::PickName(storycoop::SharedPictures(), static_cast<int>(list), key);
        if (entry.empty() || !Carries(entry)) return Tally::FitFamilyArg;
        const auto fname = ue_wrap::fname_utils::StringToFName(entry);
        if (!ue_wrap::main_gamemode_pictures::TextureOf(list, fname)) return Tally::FitFamilyRule;
        want = R::ToString(fname);
        if (storycoop::Fold(want) != storycoop::Fold(entry)) return Tally::FitFamilyArg;
        return std::nullopt;
    }
    return ResolveRequest(req, listed, list, host::Rows(), want);''')
change('    host::OnPick(piece);   // its picture is read and announced first', '''    if (static_cast<uint8_t>(req.verb[0]) == kOpShared)
        UE_LOGI("storycoop: shared picture accepted");
    host::OnPick(piece);   // its picture is read and announced first''')
shutil.copyfile(Path(__file__).with_name(header.name), header)
source.write_text(src, encoding="utf-8")
print("OK / shared picker enabled only for an active launcher index. Native judge and picture policies retained")

# Only when the fresh-world harness supplies its test index, exercise the
# ordinary PNG name instead of the native mv_ alias. Keep ALL engine verdicts.
source = root / "src/votv-coop/src/coop/dev/picture_drill_client.cpp"
src = source.read_text(encoding="utf-8")
change('#include "picture_drill_detail.h"', '#include "picture_drill_detail.h"\n#include <cstdlib>')
change('        if (!CallPick(c, mv))', '''        size_t active = 0;
        if (_wgetenv_s(&active, nullptr, 0, L"STORYCOOP_TEST_PICK") == 0 && active > 1)
            mv = g_picked.name;
        if (!CallPick(c, mv))''')
source.write_text(src, encoding="utf-8")
