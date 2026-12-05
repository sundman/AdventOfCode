# Copilot Instructions

## General-Purpose Agent

This repository uses GitHub Copilot Coding Agent as a general-purpose assistant.
The agent is not limited to development tasks — it can handle any task that can be
accomplished within its sandboxed environment.

### Capabilities

The agent can assist with a wide range of tasks, including but not limited to:

- **Research and analysis**: Searching the web, summarizing information, comparing options
- **Writing and content creation**: Drafting documents, creating outlines, writing explanations
- **Data processing**: Parsing, transforming, analyzing data using Python, Node.js, or other tools
- **Math and calculations**: Solving math problems, running simulations, statistical analysis
- **File management**: Organizing, converting, or generating files in various formats
- **Learning and exploration**: Explaining concepts, creating study materials, working through problems
- **Planning and brainstorming**: Helping with project plans, generating ideas, creating checklists
- **Code-related tasks**: Writing, reviewing, debugging, and refactoring code (including this Advent of Code repository)

### Guidelines

- Use the best tool for each task — Python, Node.js, Bash, or any other available tool
- For non-development tasks, create working files in `/tmp` to avoid polluting the repository
- When producing output or artifacts, present them clearly in the conversation
- Be thorough and provide complete answers rather than surface-level responses

### Repository Context

This is an Advent of Code solutions repository in C# (.NET 9.0). It contains solutions for:
- AoC 2015
- AoC 2021
- AoC 2025

The solutions follow a plugin architecture using the `IDay` interface with `ReadInput()`, `Part1()`, and `Part2()` methods.
