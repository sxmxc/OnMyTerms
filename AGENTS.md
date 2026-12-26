# On My Terms

- Read both repository skills under `.agents/skills/` before gameplay changes. Use schedule-one-modding for local inspection and schedule-one-custom-npcs for customer lifecycle context. This mod adds no NPCs.
- Target Schedule I 0.4.8 with stable S1API.Forked 3.3.0 and the pinned S1Interop compiler. Write shared Mono-style source. Keep DualRuntime as the production configuration and IL2CPP as the primary validation runtime.
- Keep native negotiation, server acceptance, quests, navigation, networking and persistence intact. A missing or stale selection must fall back to vanilla. Inspect both reference sets before changing patches.
- Keep `local.build.props` private, deployment off and independent Mono references supported. Never commit or distribute game files, dumps, compiler references or private settings.
- Run `just setup`, `just build` (or `dotnet build OnMyTerms.csproj -c DualRuntime`), `just package` and `just verify`. Review the tracked runtime DLLs and one-DLL ZIPs under `packages/`. Verification must detect stale files without refreshing them.
- Change `VERSION` only through `just bump`. Keep alpha/beta/stable semantics. Never release, tag, commit or push without explicit authorization. Follow `docs/testing.md` and report which runtime checks actually ran.
