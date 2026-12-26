# Learning architecture

**Draft 0.3 · Milestone 1 · For educator and engineering review**

A child who finishes the bridge with Zuppi receives the same crossing and patch as a child who solves the puzzle alone. The two sessions provide different evidence about equal groups. The game must preserve that distinction.

## What the activity teaches

Given visible groups of the same size, find the total number of objects. A child can count individual planks, skip-count or add equal quantities. Showing the groups alongside repeated addition introduces multiplication without requiring the child to read a multiplication sign. A correct choice alone cannot tell us which strategy they used.

The draft assumes counting through twelve. This is a content prerequisite for review, never an age or grade gate. Offer two pictured building plans before the question. Both use the same objective, reward and mission ending. Show the smaller plan first. Let the child choose, with a preview of the bundles and no ability labels.

| Plan | Board | Choices in display order | Worked example |
| --- | --- | --- | --- |
| Two bundles | 2 groups of 3 | 5, 6, 3 | 3 + 3 = 6 |
| Three bundles | 3 groups of 4 | 12, 4, 7 | 4 + 4 + 4 = 12 |

Show a board with actual planks. One band surrounds each bundle. Keep all groups visible and separable. Give a single instruction, “How many planks are there altogether?” The [UX specification](UX_SPECIFICATION.md) defines the controls and feedback.

## Content contract

Use the [example definition](examples/equal-groups.json) and [JSON Schema](examples/equal-groups.schema.json) as a design fixture. The example is an unpublished draft. The schema describes this activity type only. The small bounds reflect what the first board can display.

- A definition is identified by `activityId` and `revision`. Bump the revision for a changed question, plan, hint or evaluation rule. A breaking format change also increments `schemaVersion`.
- Concept, objective and prerequisites are for authors. Keep curriculum mappings separate until a curriculum is chosen. Each plan has a stable ID, relative level, group count, group size and choices.
- Bind the abstract objects to planks, localized text, pictures and spoken instructions at presentation time. The evaluator receives numbers and identifiers. It has no scene references, language strings, reward rules or network dependency.
- The mission binds the activity revision once. Resume with that revision and plan. Preserve in-progress definitions across updates or supply an explicitly tested migration. Never reinterpret a stored attempt using new numbers.

### Validate before play

1. Check the shape, integer bounds and supported schema version. Reject duplicate definition keys, variant IDs or levels. Require levels 1 and 2 for this mission.
2. Compute the answer as `groups × perGroup`. Require it exactly once in the choices. For this fixture the other choices are `perGroup` and `groups + perGroup`. Reject overlaps. These checks require arithmetic beyond JSON Schema.
3. Verify that every variant fits the board, each visual matches the numbers, every hint is supported and each enabled language has reviewed prompts, explanations and matching text for speech. A missing audio file must leave the written activity usable and fail the release check.
4. Validate the binding to the mission and its saved revision. If the definition is missing or invalid, keep the existing checkpoint, allow exploration and offer retry. Do not record an attempt.

### Check the fixture

From the repository root, use Python with `jsonschema` to check the draft against the schema. This authoring check runs outside Unity.

```sh
python3 - <<'PY'
import json
from pathlib import Path
from jsonschema import Draft202012Validator

examples = Path("docs/examples")
schema = json.loads((examples / "equal-groups.schema.json").read_text())
Draft202012Validator.check_schema(schema)
Draft202012Validator(schema).validate(json.loads((examples / "equal-groups.json").read_text()))
PY
```

Run [EqualGroupsContentTests](../game/Assets/Zuppi/Tests/EditMode/EqualGroupsContentTests.cs) in Unity Edit Mode for the arithmetic, duplicate key, hint and layout checks. [EqualGroupsDefinition](../game/Assets/Zuppi/Rules/EqualGroupsDefinition.cs) reads JSON with the Editor's built-in `System.Text.Json`, orders plans by level and keeps the authored choice order. The example remains unpublished. Visual and language review still require the playable board.

## Deterministic evaluation

[EqualGroupsSession](../game/Assets/Zuppi/Rules/EqualGroupsSession.cs) returns a new state for each change. Its record contains the binding, pending choice, feedback cue, counts and outcome. [Edit Mode tests](../game/Assets/Zuppi/Tests/EditMode/EqualGroupsSessionTests.cs) reconstruct the session from a fresh definition and a copy of that record.

The activity starts with no selection, no hints and zero submissions. The plan can change until the first hint, checked answer or worked example. A change clears the unsubmitted selection. A resumed activity restores its plan, selection, hint step, counts and feedback. Time, repeated audio, leaving, pausing and tapping an answer have no scoring effect.

| Event | State change | Feedback |
| --- | --- | --- |
| Select a choice | Replace the draft selection | Outline the choice and enable Check |
| Check without a valid selection, or repeat the same event | None | Retain current view |
| Check an offered incorrect answer | Increment submissions, record error category, clear selection | Show one relevant cue, keep the same board |
| Request Hint | Advance to the next hint, capped at two | First outline one group and name its size. Then show one addend per group, leaving the total open |
| Check the correct answer | Increment submissions and finish once | Show the groups and complete equation |
| Choose Show me | Finish as guided with the existing submission count | Show the full worked example with a static picture and explanation |
| Leave before finishing | Save the unfinished session | Return to exploration. Resume from the board |
| Any input after resolution | Keep the recorded result | Offer Build or return to the forest |

For a wrong choice matching one group's size, outline the other groups and say “Keep counting from one bundle to the next.” For the sum of the group count and size, outline every group and say “Point to each plank as you count.” This helps whether the child added the wrong numbers, miscounted or guessed. Store counts by observed choice category. These are possible explanations to try, never diagnoses of a child's thinking. Selecting a new answer is required before another Check. No timer or retry limit applies.

### Evidence and progression

Choose the first applicable outcome when the activity resolves.

| Condition | Result |
| --- | --- |
| Show me chosen at any point before resolution | `guided` |
| Correct after one or more hints | `hinted` |
| Correct after a wrong submission with no hints | `retried` |
| Correct on the first submission without hints | `independent` |

Save the definition and plan IDs, revision, highest hint step, submission count, counts for the two wrong-choice categories and outcome. A guided result may have zero submissions. A pending session also stores any draft choice and the feedback needed to resume. Do not store names, tap histories, audio or elapsed time.

For this slice, record that the concept was encountered and how the activity ended. One example never grants mastery, changes a grade, assigns a curriculum or unlocks a harder mission. The adventure receives only the fact that the activity resolved. It can now offer the build action. See [checkpoint handling](TECHNICAL_ARCHITECTURE.md#saving-and-recovery).

For milestone 2, evaluate new examples across sessions and a later review before proposing mastery. Keep evidence per concept and subject. A possible next step after guided work is another concrete representation. After an independent solve, try the concept in a different setting. Educators must define and validate thresholds, review intervals and overrides before automated advancement. Keep the same separation for reading and Korean. Hangul, listening materials and published explanations require qualified review and curated audio.

## Test cases for the evaluator

Each row starts fresh unless it specifies a resume. Every resolved row enables the same build action.

| Plan | Actions | Expected state |
| --- | --- | --- |
| Two | Select 5, change to 6, check | Independent, 1 submission, 0 errors |
| Two | Check 3, check 5, check 6 | Retried, 3 submissions, 1 error of each kind |
| Three | Hint, hint, hint, check 12 | Hinted, step 2, 1 submission |
| Three | Check 7, hint, select 12, quit, resume, check | Hinted, step 1, 2 submissions, 1 sum error |
| Two | Show me, quit, resume | Guided, 0 submissions, ready to build |
| Three | Check 4, Show me | Guided, 1 submission, 1 single-group error |
| Two | Select 6, leave, resume | Pending, 0 submissions, 6 selected |
| Three | Check 12 twice from one selection | One result and 1 submission |
| Either | Unknown plan, overlapping choices or unsupported revision | No result, previous save intact |

## Reading · Follow the clues

A child reads one or two short sentences and uses their details to choose between places that look alike. It assumes the child can read short sentences, with **Listen** for a child who cannot yet. This is a proposal for an educator to review.

The [example](examples/follow-clues.json) and [schema](examples/follow-clues.schema.json) define nine places in three groups (doors, stones and leaf piles) and three trails of three clues. Each place lists its details. Each clue names its place and the words that carry the details. Check the pair with the script above, using these two file names. [FollowCluesDefinition](../game/Assets/Zuppi/Rules/FollowCluesDefinition.cs) also makes sure that reading matters:

- Every clue has at least one other place in its group, and one of its words rules out each of them.
- Every key word is in the sentence, and no place is the answer twice.

| Event | State change | Feedback |
| --- | --- | --- |
| Look at a place in another group, or without a clue | None. This is exploring | A friendly line about the place |
| Look at a wrong place in the clue's group | Record that place once, however often it is tried | “Not this one.” The first word that does not fit is larger and colored |
| Hint | Mark the clue as hinted | All its key words are larger and colored |
| Show me | Mark it as shown | A gold ring marks the place and Zuppi looks that way |
| Listen | Record that the clue was heard, when the voice can be heard | The clue is read aloud |
| Look at the right place | Finish the clue once | The place opens and the next clue appears |

Outcomes use the same names and order as the bridge: guided, hinted, retried, then independent. Hearing a clue does not change the outcome, but it is saved beside it, because understanding by listening is different from reading. An `independent` result that was heard is not evidence of reading. Nothing is timed, and no result unlocks or withholds anything.

**History** · 0.3 adds the reading clues. 0.2 adds the implemented evaluator and fixture checks. 0.1 introduced the equal-groups contract, review fixture and evaluation cases.
