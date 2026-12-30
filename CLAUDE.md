# Project Kustos: for Claude

The rules are in `README.md`, from **Working on the code** to the end. Read
*Checks*, *The two instances*, *How a change is made* and *Conventions* before
changing anything, and look up the part you change under *Architecture*. This
file only says what must not be missed; where the two differ, the README holds.

## Always

- This repository is public. Nothing personal in code, docs, examples, branch
  names, commit messages or pull requests: no real records, names, places,
  machine names or folder paths. Use invented ones.
- One program, `_kustos.py`: Python 3.10+, standard library only. A new tool is
  a command of it, never a script beside it.
- Code, docs and commits in English. What the interface says goes through
  `tr(...)`, with its Portuguese in the `PT` dict.
- `_kustos.py` is very long: search it and read the part you need.
- The README is kept in step with the program, in the same commit.
- End commit messages with `Co-Authored-By: Claude <noreply@anthropic.com>`.
- Answer the owner in the language they write in. Never ask for a password or
  a token.

## In the cloud, or in any clone

You have the program and none of the owner's records. Do not ask for them.

1. Work on a branch, never on `main`.
2. Test on invented records, in a folder outside the repository (`python3`
   where there is no `python`):

   ```
   python -m py_compile _kustos.py
   python tools/demo_base.py ../kustos_demo fresh
   python _kustos.py --base ../kustos_demo doctor
   python _kustos.py --base ../kustos_demo web --no-open
   ```

   The doctor must report 0 errors. The last one serves the page until it is
   stopped: look at what you changed there, at a phone's width too.
3. Open a pull request to `main`. The owner reads it and merges it: do not
   merge, and never force push. Pushing your own branch needs no further
   asking.
4. Say in it, in a few plain words, what changed for whoever uses Kustos, what
   you ran and what came out, and what you could not test. The owner may be
   reading on a phone. `Kustos.exe`, the Tk window, `service` and `backup` need
   the owner's computer: say so when a change touches them.
5. A change in how data is saved, merged or deleted is said first, at the top.

## In the owner's own checkout

If a base's `_kustos_program.txt` points at this folder, or you are not sure,
this is the program in daily use, and a saved file is live at once. Stay on
`main`, follow *How a change is made* step by step, and commit or push only
when the owner asks.
