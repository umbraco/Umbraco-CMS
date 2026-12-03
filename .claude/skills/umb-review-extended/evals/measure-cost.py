#!/usr/bin/env python3
"""Measure what a umb-review-extended run cost.

Usage: measure-cost.py <orchestrator-agent-id> [<orchestrator-agent-id> ...]

Reads the Claude Code subagent transcripts of each orchestrator and of every
subagent it dispatched, sums the API `usage` fields per pass, and prints token
totals and a list-price cost. The per-agent "tokens" number Claude Code reports
on completion is only the final context size; this sums every turn.

Prices are USD per million tokens (Anthropic list prices, checked 2026-11-03).
Update PRICES when they change; billing in credits may differ from list price.
"""
import glob
import json
import os
import re
import sys
from collections import defaultdict

# model id -> (input, cache write 5m, cache write 1h, cache read, output)
PRICES = {
    "claude-fable-5-2": (8.00, 10.00, 16.00, 0.20, 40.00),
    "claude-opus-5-5": (4.00, 5.00, 8.00, 0.20, 20.00),
    "claude-sonnet-5-5": (2.00, 2.50, 4.00, 0.10, 10.00),
    "claude-haiku-5-5": (0.10, 0.125, 0.20, 0.01, 0.50),
}
ROOT = os.path.expanduser("~/.claude/projects")


def transcript(agent_id):
    hits = glob.glob(os.path.join(ROOT, "*", "*", "subagents", f"agent-{agent_id}.jsonl"))
    return hits[0] if hits else None


def read(agent_id):
    """Return (usage totals by model, turns, first-turn size, children)."""
    path = transcript(agent_id)
    if not path:
        return None
    per_message, children = {}, []
    for line in open(path):
        try:
            row = json.loads(line)
        except ValueError:
            continue
        message = row.get("message")
        if row.get("type") == "assistant" and isinstance(message, dict) and message.get("usage"):
            per_message[message["id"]] = (message.get("model"), message["usage"])
        result = row.get("toolUseResult")
        if isinstance(result, dict) and result.get("agentId"):
            brief = re.search(r"references/([a-z-]+)\.md", result.get("prompt", ""))
            children.append((result["agentId"], brief.group(1) if brief else "other"))
    totals = defaultdict(lambda: [0, 0, 0, 0, 0])
    first = None
    for model, usage in per_message.values():
        creation = usage.get("cache_creation") or {}
        write_1h = creation.get("ephemeral_1h_input_tokens", 0)
        write_5m = usage.get("cache_creation_input_tokens", 0) - write_1h
        row = (usage.get("input_tokens", 0), write_5m, write_1h,
               usage.get("cache_read_input_tokens", 0), usage.get("output_tokens", 0))
        if first is None:
            first = row[0] + row[1] + row[2] + row[3]
        for i, value in enumerate(row):
            totals[model][i] += value
    return totals, len(per_message), first or 0, children


def cost(totals):
    usd = 0.0
    for model, tokens in totals.items():
        price = PRICES.get(model)
        if price is None:
            print(f"  ! no price for {model}; its tokens are not costed", file=sys.stderr)
            continue
        usd += sum(t * p for t, p in zip(tokens, price)) / 1e6
    return usd


def report(orchestrator):
    data = read(orchestrator)
    if data is None:
        print(f"{orchestrator}: transcript not found")
        return
    passes = defaultdict(lambda: {"agents": 0, "turns": 0, "first": 0, "totals": defaultdict(lambda: [0] * 5)})

    def add(name, agent_data):
        totals, turns, first, _ = agent_data
        entry = passes[name]
        entry["agents"] += 1
        entry["turns"] += turns
        entry["first"] += first
        for model, tokens in totals.items():
            for i, value in enumerate(tokens):
                entry["totals"][model][i] += value

    add("orchestrator", data)
    queue = list(data[3])
    while queue:
        agent_id, name = queue.pop()
        child = read(agent_id)
        if child is None:
            continue
        add(name, child)
        queue.extend(child[3])

    print(f"\n== {orchestrator}")
    print(f"{'pass':<16}{'agents':>7}{'turns':>7}{'turn-1':>8}{'cache read':>12}{'cache write':>12}{'output':>9}{'USD':>8}  models")
    grand = 0.0
    sums = [0, 0, 0, 0, 0]
    for name in sorted(passes, key=lambda n: -cost(passes[n]["totals"])):
        entry = passes[name]
        tokens = [sum(t[i] for t in entry["totals"].values()) for i in range(5)]
        usd = cost(entry["totals"])
        grand += usd
        sums = [a + b for a, b in zip(sums, [entry["agents"], entry["turns"], tokens[3], tokens[1] + tokens[2], tokens[4]])]
        models = ",".join(sorted(m.replace("claude-", "") for m in entry["totals"] if m))
        print(f"{name:<16}{entry['agents']:>7}{entry['turns']:>7}{entry['first'] // entry['agents']:>8,}"
              f"{tokens[3]:>12,}{tokens[1] + tokens[2]:>12,}{tokens[4]:>9,}{usd:>8.2f}  {models}")
    print(f"{'TOTAL':<16}{sums[0]:>7}{sums[1]:>7}{'':>8}{sums[2]:>12,}{sums[3]:>12,}{sums[4]:>9,}{grand:>8.2f}")


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    for agent in sys.argv[1:]:
        report(agent)
