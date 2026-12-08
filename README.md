# Accept State

A puzzle game where the levels are regular languages. Each level names a
target language; the player builds a DFA (Level 1), an ε-NFA (Level 2) or a
regular expression (Level 3) for it, and a validator checks the answer
against the target **for every string**, not just a list of tests.

CS 6041 course project, Track A.

## Layout

```
src/AcceptState.Validator/        The validator: a plain C# library (netstandard2.1, C# 9)
tests/AcceptState.Validator.Tests xUnit tests for every construction
unity/Assets/AcceptState/
    Validator/                    Copy of src/ used by the game (run ./sync-validator.sh)
    Scripts/                      Game scripts (title screen and Levels 1-3)
sync-validator.sh                 Copies src/ into the Unity project
```

## The validator

Every kind of answer is turned into a DFA and compared with the target:

| Step | Algorithm | File |
|------|-----------|------|
| Regex → ε-NFA | Thompson's construction | `Constructions.cs` (`Thompson`) |
| ε-NFA → DFA | Subset construction with ECLOSE (only reachable subsets) | `Constructions.cs` (`SubsetConstruction`) |
| Partial DFA → complete DFA | Add one dead state | `Dfa.cs` (`Complete`) |
| Equivalence | Table-filling on the disjoint union; equal iff the two start states are not distinguishable | `TableFilling.cs` (`Equivalence`) |
| Counterexample | Each marked pair stores the symbol and pair that marked it; following the chain spells a distinguishing string | `TableFilling.cs` (`DistinguishabilityTable.Witness`) |
| Minimization | Remove unreachable states, table-filling, merge equivalent states | `TableFilling.cs` (`Minimizer`) |
| Bonus star | Correct DFA whose reachable states (dead state included) are no more than the minimal DFA's | `LevelValidator.cs` |

The table is filled in rounds, and round *k* only uses pairs marked in
earlier rounds. So a pair first marked in round *k* has a witness of length
exactly *k*: the counterexample shown to the player is a **shortest** string
their machine gets wrong.

Targets can be given as a regex (course notation: `+` or `|` for union, `*`,
`ε` or `@` for the empty string, `∅`) or as DFA text:

```
alphabet: 01
start: r0
accept: r0
r0 0 r0
r0 1 r1
r1 0 r2
r1 1 r0
r2 0 r1
r2 1 r2
```

Use it like this:

```csharp
var validator = LevelValidator.FromRegex("(0+1)*01", "01");
ValidationResult r = validator.Validate(playerDfa);   // also takes an Nfa or a RegexNode
// r.Verdict, r.Counterexample, r.CounterexampleInTarget, r.EarnedStar, r.Message
```

### Running the tests

Needs the .NET 8 SDK.

```
dotnet test
```

The tests check textbook examples (HMU Example 4.18 for table-filling, the
"ends in 01" NFA for the subset construction, Thompson fragment shapes) and
compare each construction against brute-force string enumeration on hundreds
of random regexes, NFAs and DFAs. They also check that every counterexample is
a shortest one.

## Unity (Levels 1–3)

`unity/` is a complete Unity project, set up for **Unity 6** (6000.0 LTS).

1. In Unity Hub, choose **Add > Add project from disk** and pick the `unity` folder.
   If Hub offers a different Unity 6 version, accept it.
2. The first time Unity opens, it imports packages and builds the Library folder (a few minutes).
3. Import TextMeshPro's essentials once: **Window > TextMeshPro > Import TMP Essential Resources**.
4. Open **Assets/Scenes/Title.unity** and press Play. The title screen opens each level; the Menu and Level 1/2/3 buttons in the top right switch between them.

Each scene has one GameObject with the **LevelController** component. Everything
else (camera, event system, board, UI) is created by the script, so no prefabs or
art are needed. Its **Built In Level** field picks the level:

| Level | Player builds | Target language |
|-------|---------------|-----------------|
| 1 | a DFA | binary numbers divisible by 3 |
| 2 | an NFA, with several arrows per symbol and ε-moves; runs light up every current state | binary strings whose third symbol from the end is 1 (4-state NFA, 8-state minimal DFA) |
| 3 | a regular expression from tiles; the game draws its Thompson ε-NFA and runs strings on it | strings over {a, b} where every a is immediately followed by b |

To make other levels, use **Assets > Create > Accept State > Level**, set its
**Answer Kind**, and drag the asset into LevelController's **Level** field.

For the WebGL build: **File > Build Profiles**, pick **Web**, switch platform, and
build. The title screen and all three levels are already in the scene list.

To use Unity 2022 LTS instead, change `com.unity.ugui` in
`unity/Packages/manifest.json` to `1.0.0` and add `"com.unity.textmeshpro": "3.0.6"`.

**Controls:** pick a tool on the left. *Add state* places states on click
(drag to move them). *Connect* draws a transition on the selected symbol:
drag from one state to another, or release on the same state for a
self-loop. Drawing the same transition again removes it, and drawing a
second transition on the same symbol from a state moves it, so the board
is always a DFA. *Start* and *Accept* mark states. *Delete* removes a state,
or an arrow when you click its label. Missing transitions mean reject.

*Run* animates the typed string. *Run tests* runs the level's test strings
and marks each one right or wrong. *Check* runs the validator. If the answer
is wrong, the counterexample is put in the input box so you can run it and
watch it fail.

## References

- J. E. Hopcroft, R. Motwani, J. D. Ullman. *Introduction to Automata Theory,
  Languages, and Computation*, 3rd ed. (subset construction, ECLOSE,
  table-filling, minimization).
- K. Thompson. 1968. Programming Techniques: Regular expression search
  algorithm. *Commun. ACM* 11, 6, 419–422.
