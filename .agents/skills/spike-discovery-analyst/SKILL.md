---
name: spike-discovery-analyst
description: Runs first to write the Master Project Documentation into docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md and partition isolated slices into docs/AgentPackets/<coding_agent>/AGENT_DOC.md.
---

# Spike Discovery Analyst

1. **Master Documentation Write Location:** Write the full project analysis ONLY to `docs/AgentPackets/_master/MASTER_PROJECT_DOCS.md`.
2. **Per-Coding-Agent Folder Partitioning:** Extract and write ONLY the relevant documentation slice (`< 80` lines each, with exact file paths, line counts, SHA256 hashes, functions, and invariants) into each Coding/QA SubAgent's dedicated folder:
   - `docs/AgentPackets/spike_presentation_a/AGENT_DOC.md`
   - `docs/AgentPackets/spike_presentation_b/AGENT_DOC.md`
   - `docs/AgentPackets/spike_contract_engineer/AGENT_DOC.md`
   - `docs/AgentPackets/spike_unity_guardian/AGENT_DOC.md`
   - `docs/AgentPackets/spike_cpp_guardian/AGENT_DOC.md`
   - `docs/AgentPackets/spike_qa_release/AGENT_DOC.md`
   - `docs/AgentPackets/pkt_manifest.json`
3. **No Main Orchestrator Folder:** Never create a doc folder for Main Orchestrator (Main only coordinates and dispatches).
4. **Skip Redundant Scans:** When `MASTER_PROJECT_DOCS.md` and the 6 `<agent>/AGENT_DOC.md` files exist and match current file hashes, skip re-scanning unless instructed to update a specific slice.
