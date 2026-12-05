# affinity-on-linux.exe

The launcher. It starts Affinity with the Affinity on Linux loader, it is what
makes double-clicking a `.af`, `.afphoto`, `.afdesign` or `.afpub` file open
that document in Affinity, and it hands the Canva sign-in back to Affinity.
It goes beside `Affinity.exe`.

`Exec=` in `Affinity.desktop` points at this rather than at `Affinity.exe`, and
carries `%F`, so the file manager hands it the selected documents.

## Why it has to exist

Wine converts `argv[0]` to a DOS path but passes **arguments through verbatim**.
A file manager hands over `/home/you/art.afphoto`, Affinity receives that string
unchanged, and cannot open it. Something running inside the prefix has to do the
conversion, which is `kernel32!wine_get_dos_file_name`.

It does three other things that need to happen inside the prefix:

- **Serializes double-clicks** on a named mutex. Two quick double-clicks
  otherwise both decide "not running" and both cold start.
- **Detects a running instance.** Inside the prefix `Process.GetProcessesByName`
  sees only this prefix.
- **Watches for the startup stall.** It waits up to 45s for a titled window,
  then kills the attempt and retries, up to three times.

## Husks

Closing Affinity does not always end its processes. What is left has no window,
no document and a handful of threads, and it lingers -- but it still owns
Affinity's single-instance registration. A document handed to one is silently
discarded, and the forwarding process then starts an instance of its own
without the document: a blank window with no tab, from a double-click that
looks like it did nothing.

So the handler will not take a process list as proof that Affinity is running.
A window proves it, and so does a thread count of 40 or more -- a live instance
runs at 150+, and one still starting passes fifty within seconds. A low count
proves nothing, because a closing instance descends through every value on its
way down; one was caught at 17.

When there are processes but neither of those, it waits out the whole startup
window for a window to appear. Anything genuinely starting produces one -- the
hook exists for about thirty seconds before Affinity.exe does, and missing it
there is what cold starts a rival on a second double-click. If none appears,
what is left is husks, and they are cleared before the cold start so the
handoff cannot land on one.

The asymmetry is deliberate: mistaking a husk for a live instance costs an
unopened document, while mistaking a live instance for a husk kills the user's
session and whatever was unsaved in it. Nothing is declared dead early.

## Warm and cold

- **Warm** (an instance is up): hands the document straight to `Affinity.exe` and
  lets Affinity's own single-instance handoff forward it. Nothing is loaded into
  that process: it forwards the document and exits in about a second.
- **Cold**: starts `Affinity.exe` with the documents, properly quoted, and loads
  the Affinity on Linux fixes into it: once its .NET runtime is up (`clrjit.dll`
  loaded), a remote thread loads `aol-bootstrap.dll`, which starts
  `aol-loader.dll`. If that fails, Affinity runs without the fixes.

An install from before the fixes, with AffinityPluginLoader, still goes through
its `AffinityHook.exe`. That hook forwards its arguments with
`string.Join(" ", args)`, so a cold start whose path contains a space goes
two-stage there: start the hook with no document, wait for the window, then hand
the document over as a warm handoff.

8.3 short paths were tried first and rejected: they open the right file, but
Affinity keeps the short name as the document's identity, so the tab and Recent
Documents would read `BRAN~ECI.AF`.

## Raising the window

It does not raise the window, deliberately — Affinity brings itself forward when
it takes the handoff.

That needs a Wine fix. On a stock wineserver, `SetForegroundWindow` is refused
with `ERROR_ACCESS_DENIED` for **every** Wine process whenever the X input focus
is on a window that does not belong to Wine — including an application raising
its own window. Without that fix the document still opens, but the window stays
behind the file manager.

## The Canva sign-in

As the `affinity://` handler it takes the sign-in callback
(`affinity://canva/authorize?...`) and passes it to `Affinity.exe` untouched,
as Windows does (`HKCR\affinity\shell\open\command`), with no lock-file wait.
Its log records the address without the query, which carries the sign-in code.

## Building

Built by the repository's `build.sh` with the rest of the loader (C# 5,
deterministic), and released in `aol-loader-<version>.tar.xz` beside the
loader's files. Since 1.2.0; before that it was built with Mono's `mcs` and
shipped by the installer on its own.
