# Tests_Hosted

Scratch, capture, and bring-up artifacts for hosted C targets (WASM, asm.js, NaCl, PNaCl).

| Subfolder | Contents |
|-----------|----------|
| `expected/` | Former `_hosted_expected/` bring-up outputs and smoke captures |
| `logs/` | Suite run logs (`*_suite_final.txt`, `*.log`, etc.) |
| `scratch/` | Temporary C/JS/Wasm experiments (e.g. Boehm spill probes) |

**Do not** write new scratch or suite Tee-Object logs into the repo root — put them under `Tests_Hosted/logs` or `Tests_Hosted/scratch`.

Run one compiler suite at a time (shared `Tests/out` layout); see `AGENTS.md` Testing Requirements.

Canonical per-test expected output files remain in `Tests/<Name>/ExpectedOutput*.txt`.
