# Contributing

Thanks for checking out **antigravity-hakimi-suite**! Issues and pull requests are welcome.

## Guidelines
- Keep `pet/HakimiPet.cs` zero-dependency and compilable via Windows' built-in `.NET Framework 4.x` `csc.exe`.
- Never add keylogging or content reading to the typing rhythm hook — timestamps only.
- Keep `theme/` assets strictly inside Antigravity `/theme` limits (`.webp` <= 4 MiB, valid 6-digit hex core seeds).
- Test locally by running `powershell -ExecutionPolicy Bypass -File .\install.ps1` and checking CI passes before opening a PR.
