# Tests_Hosted

Local scratch for hosted C targets (WASM, asm.js, NaCl, PNaCl) and other suite by-products: suite logs, publish captures, browser profiles, temporary C/JS/Wasm experiments.

Everything under this folder is gitignored except this README. Put new scratch and suite Tee-Object logs here, never in the repo root.

Run one compiler suite at a time (shared `Tests/out` layout); see `AGENTS.md` Testing Requirements.

Canonical per-test expected output files remain in `Tests/<Name>/ExpectedOutput*.txt`.
