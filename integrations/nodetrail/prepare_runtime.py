"""Build a separate NodeTrail runtime from the submitted archive, without its secrets."""

import argparse
import shutil
from pathlib import Path, PurePosixPath
from zipfile import ZipFile


def enable_session_recovery(path: Path) -> None:
    original = path.read_text(encoding="utf-8")
    marker = '  const locks = useRef(new Set<string>());'
    recovery = '  const recoveredTopic = useRef("");'
    if recovery in original:
        return
    old = '''        const review = await client.review(
          learner,
          next.subject_slug,
          controller.signal,
        );'''
    new = '''        const review = await client.review(
          learner,
          next.subject_slug,
          controller.signal,
        ).catch(async (caught: unknown) => {
          if (controller.signal.aborted || !(caught instanceof DataError) ||
              caught.status !== 401 || recoveredTopic.current === topicId) throw caught;
          recoveredTopic.current = topicId;
          const renewed = await client.learner(controller.signal);
          if (controller.signal.aborted) return null;
          try {
            localStorage.setItem(sessionKey, JSON.stringify({ learner: renewed, topicId }));
          } catch {
            /* Browser storage is optional. */
          }
          setLearner(renewed);
          return null;
        });
        if (review === null) return;'''
    if original.count(marker) != 1 or original.count(old) != 1:
        raise ValueError("Unexpected NodeTrail web session code")
    path.write_text(original.replace(marker, marker + "\n" + recovery).replace(old, new), encoding="utf-8")


def normalize_upload_text(path: Path) -> None:
    original = path.read_text(encoding="utf-8")
    old = 'unicodedata.normalize("NFC", p.text)'
    new = 'unicodedata.normalize("NFC", p.text.replace("\\x00", ""))'
    if new in original:
        return
    if original.count(old) != 1:
        raise ValueError("Unexpected NodeTrail upload normalization code")
    path.write_text(original.replace(old, new), encoding="utf-8")


def apply_bookus_ui(web: Path) -> None:
    assets = Path(__file__).with_name("bookus-ui")
    substitutions = {
        "app/layout.tsx": [
            ('import "./journal.css";', 'import "./journal.css";\nimport "./bookus.css";'),
            ('title: `${vi.app} — ${vi.tagline}`,', 'title: "Học cùng AI – BookUs",'),
        ],
        "components/workspace.tsx": [
            ('  GitBranch,\n', ''),
            ('  const tier = "pro";', '''  const tier = "pro";
  const topicLabel = learning.topicTitle || graph.nodes[0]?.name_vi ||
    (learning.topicId ? "Bài học từ tài liệu" : "Chưa có bài học");'''),
            ('        tier,\n      });', '        tier,\n      }, file?.name.replace(/\\.(pdf|docx)$/i, "") || goal);'),
            ('<GitBranch size={25} />', '<BookOpen size={22} />'),
            ('          {t.app}\n          <span className="brand-period">.</span>', '          BookUs'),
            ('        <div className="sidebar-caption">{t.workspace}</div>\n', ''),
            ('<button key={id} onClick={() => navigate(id)}>', '<button key={id} aria-current={screen === id ? "page" : undefined} onClick={() => navigate(id)}>'),
            ('subject={learning.subject || t.live.noTopic}', 'subject={topicLabel}'),
            ('${learning.subject || t.live.noTopic}', '${topicLabel}'),
            ('              onWhy={() => setTraceOpen(true)}\n', ''),
            ('''          {screen === "reviews" && (
            <>
              <PageHeading
                title={t.nav.reviews}
                description={t.live.reviewsHelp}
              />''', '''          {screen === "reviews" && (
            <>
              <PageHeading title={t.nav.reviews} description={topicLabel} />
              <div className="bookus-review-layout">
                {!confirmed && approval}'''),
            ('''                onRetry={() => void learning.loadReviews()}
              />
            </>''', '''                onRetry={() => void learning.loadReviews()}
              />
              </div>
            </>'''),
        ],
        "components/use-learning.ts": [
            ('  const [topicId, setTopicId] = useState("");', '  const [topicId, setTopicId] = useState("");\n  const [topicTitle, setTopicTitle] = useState("");'),
            ('        setTopicId(saved.topicId);', '''        setTopicId(saved.topicId);
        if (typeof saved.title === "string" && !/^topic-[a-f0-9]{32}$/i.test(saved.title.trim())) {
          setTopicTitle(saved.title.trim().slice(0, 160));
        }'''),
            ('  async function createTopic(input: TopicRequest) {', '  async function createTopic(input: TopicRequest, displayTitle = "") {'),
            ('      setTopicId(result.topic_id);', '''      setTopicId(result.topic_id);
      const title = /^topic-[a-f0-9]{32}$/i.test(displayTitle.trim()) ? "" : displayTitle.trim().slice(0, 160);
      setTopicTitle(title);'''),
            ('JSON.stringify({ learner: id, topicId: result.topic_id })', 'JSON.stringify({ learner: id, topicId: result.topic_id, title })'),
            ('JSON.stringify({ learner: renewed, topicId })', 'JSON.stringify({ learner: renewed, topicId, title: topicTitle })'),
            ('[client, learner, topicId, pollVersion, applyReview]', '[client, learner, topicId, topicTitle, pollVersion, applyReview]'),
            ('    topicId,\n', '    topicId,\n    topicTitle,\n'),
        ],
    }
    for relative, edits in substitutions.items():
        target = web / relative
        source = target.read_text(encoding="utf-8")
        for old, new in edits:
            if source.count(old) != 1:
                raise ValueError(f"Unexpected NodeTrail interface code in {relative}")
            source = source.replace(old, new, 1)
        target.write_text(source, encoding="utf-8")
    for name in ("sena.tsx", "journal-overview.tsx", "adaptive-review.tsx", "assessment-review.tsx"):
        shutil.copyfile(assets / name, web / "components" / name)
    shutil.copyfile(assets / "bookus.css", web / "app" / "bookus.css")
    shutil.copyfile(assets / "bookus-mascot.png", web / "public" / "bookus-mascot.png")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    root = args.destination.resolve()
    root.mkdir(parents=True)
    prefixes = (
        "apps/api/app/", "apps/web/app/", "apps/web/components/", "apps/web/lib/",
        "apps/web/messages/", "apps/web/public/", "data/sources/", "data/golden/",
        "supabase/migrations/", "scripts/",
    )
    files = {
        "apps/api/pyproject.toml", "apps/api/uv.lock", "apps/web/package.json",
        "apps/web/pnpm-lock.yaml", "apps/web/postcss.config.mjs", "apps/web/tsconfig.json",
        "docker-compose.yml",
    }
    with ZipFile(args.archive) as archive:
        for entry in archive.infolist():
            if entry.is_dir() or not entry.filename.startswith("SenaEmpire36/"):
                continue
            member = entry.filename.removeprefix("SenaEmpire36/")
            if member not in files and not member.startswith(prefixes):
                continue
            path = PurePosixPath(member)
            if path.is_absolute() or "\\" in member or ":" in member or ".." in path.parts:
                raise ValueError("Unexpected path in NodeTrail archive")
            if any(part.startswith(".") or part == "__pycache__" for part in path.parts):
                continue
            target = root.joinpath(*path.parts)
            target.parent.mkdir(parents=True, exist_ok=True)
            with archive.open(entry) as src, target.open("xb") as dest:
                shutil.copyfileobj(src, dest)
    enable_session_recovery(root / "apps/web/components/use-learning.ts")
    normalize_upload_text(root / "apps/api/app/uploads/reader.py")
    apply_bookus_ui(root / "apps/web")
    print(f"NodeTrail runtime prepared in {root}")


if __name__ == "__main__":
    main()
