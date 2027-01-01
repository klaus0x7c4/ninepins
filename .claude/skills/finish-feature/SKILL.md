---
name: finish-feature
description: Put the current feature branch on main as one commit and keep the branch. Use when the user asks to squash, merge or "fass den Branch zusammen", "pack den Branch auf main", "mach den Merge". Only for the code owner's own branches, not for pull requests of others and not for a plain commit.
---

# Finish a feature branch

The user gets one commit on `main` per feature branch; the branch stays as it is. Never push: the user pushes.

1. **Check the state.** `git status --short` must be empty; otherwise show what is open and ask. `git fetch`, then
   `git rev-list --left-right --count main...origin/main`: if `origin/main` is ahead, stop and say so.
   If `git merge-base main HEAD` is not `main`, `main` has moved on: say so and ask before merging.
2. **Check the content** of `git diff main...HEAD`:
   - Docs match the code: roadmap items ticked, answered questions moved (see "Planning docs" in `CLAUDE.md`), ADRs,
     glossary, both resx files.
   - No leftovers: temporary tests, debug output, real names or other data from `docs/resources/`.
   - Version in `Directory.Build.props` (Q79): if the app changed for the users and the version did not, ask whether
     it should be raised. No changelog entry, that comes with a release (ADR-0025).

   Correct what is clear in a commit on the branch. Ask about the rest.
3. **Test.** `dotnet test NinePins.slnx` must pass. If documents or templates changed, run the skill `check-documents`.
4. **Squash.**

   ```
   B=$(git branch --show-current)
   git switch main && git merge --squash "$B" && git commit -F - <<'EOF'
   <message>
   EOF
   git diff --quiet main "$B" && echo "identical to the branch"
   git status -sb; git log --oneline -3
   ```

   Message in English, in the style of `git log`: a summary line in the imperative (with milestone and part if it has one),
   a short paragraph with what changes for the user, then bullets for the rest. It describes the result, not the
   steps on the branch.
5. **Report in German:** the commit, test result, that the branch still exists and that nothing was pushed.
