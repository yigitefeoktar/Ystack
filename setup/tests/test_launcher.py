"""Check that the launcher follows changes to the published skill folders."""

from pathlib import Path
import runpy
from tempfile import TemporaryDirectory
import unittest

ROOT = Path(__file__).resolve().parents[2]
build = runpy.run_path(str(ROOT / "setup" / "build_launcher.py"))["build"]


class LauncherTests(unittest.TestCase):
    def test_catalog_add_rename_and_remove(self):
        with TemporaryDirectory() as temp:
            root = Path(temp)
            (root / "launcher").mkdir()
            (root / "launcher" / "index.html").write_text("<!-- YSTACK_SKILLS -->", encoding="utf-8")
            skills = root / "skills"
            first = skills / "first"
            first.mkdir(parents=True)
            skill = first / "SKILL.md"
            skill.write_text('---\nname: first\ndescription: "Read <notes>."\n---\n', encoding="utf-8")
            output = root / "index.html"

            build(root, output)
            initial = output.read_text(encoding="utf-8")
            self.assertIn('data-copy="$first"', initial)
            self.assertIn("Read &lt;notes&gt;.", initial)

            second = skills / "second"
            first.rename(second)
            (second / "SKILL.md").write_text("---\nname: second\n---\n", encoding="utf-8")
            first.mkdir()
            skill.write_text("---\nname: first\n---\n", encoding="utf-8")
            build(root, output)
            self.assertIn('data-copy="$second"', output.read_text(encoding="utf-8"))
            self.assertIn('data-copy="$first"', output.read_text(encoding="utf-8"))

            skill.unlink()
            build(root, output)
            refreshed = output.read_text(encoding="utf-8")
            self.assertIn('data-copy="$second"', refreshed)
            self.assertNotIn('data-copy="$first"', refreshed)


if __name__ == "__main__":
    unittest.main()
