# The docs

**Status:** built. **For:** the docs, between 0.5 and the next release. **Date:** 2027-01-01.

Depot's docs came with it from VentureOS, and were written for whoever was working on it. This gives the people using Depot a guide of their
own on the web, and sorts out the rest.

## Why

- **The guide was hidden.** It was in a comment in the README, where it was kept up to date and nobody could read it.
- **The README was too long** for someone deciding whether to try Depot.
- **The design was a log.** 102 decisions in the order they were made, with reversed ones still among them.
- **Depot was described as a designer for windows.** It has made whole games since 0.3.

## Goals

- A guide on the web, laid out as Apple's DocC lays out [Hudini's](https://tonytins.github.io/Hudini/documentation/hudini/): a
  page for each idea, grouped by topic, with a reference.
- A README someone can read in a minute.
- One home for each fact.

## Non-goals

- **A copy of DocC.** Step-by-step tutorials with code beside them aren't something mdBook does.
- **The UIScript format.** Hudini keeps its spec, and the guide links to it.

## What was considered

| Question | Chosen | Not chosen |
| --- | --- | --- |
| What makes the site | mdBook | DocC, which is for Swift packages, and Depot is mostly C# |
| What's on it | What people using Depot need | Everything in `docs/` too, which would mix two kinds of reader |
| Where its pages are | In `book/`, which is their only copy | In `docs/`, beside the project's own |
| Checking links, which mdBook doesn't | A short script in `book/` | Another tool to depend on |
| The old decisions | A design for each release, as Rhodium has, and the log in the archive | One long page, by date or by subject. By subject was built first, in phase 3 |

## Phases

1. **Scaffolding:** mdBook, the link check, and publishing.
2. **The guide and its reference,** and the README again.
3. **The project's own docs:** the designs, their archive, the architecture, and an index.
4. **A first game and the sample games,** with pictures.

## Risks

- **Pictures go stale.** They're of Depot's own window, so a change to it means taking them again.
  The samples' pictures are copies of the ones in `examples/`, since mdBook only publishes what's in `book/src`.
- **Code in the guide isn't checked by a test.** The examples in Your First Game and Writing Scripts were played by hand.
