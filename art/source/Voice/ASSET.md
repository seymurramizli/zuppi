# Voice · Work board and clues

**Status** — prototype. The creator chose Amy from six voices on 24 December 2026. An educator should approve the wording. No release approval.
**Prepared by** — Claude Code for Zuppi, 24 December 2026.

This is a computer voice, Amy (British English), from [Amazon Polly's generative engine](https://docs.aws.amazon.com/polly/latest/dg/generative-voices.html). It was made in the creator's AWS account from the lines in [RECORDING.md](RECORDING.md). Only those lines were sent. On 25 December 2026 `same-number`, `add-two-bundles` and `add-three-bundles` were made again with the same settings after a wording change. `same-number` keeps its file name, although its words changed. On 26 December `count` and `other-bundles` were made again after a [second review](../../../docs/educator-review/ai-review.md), and a speech recognizer heard both correctly. The same day the five `tap-` lines were added to explain the board's buttons, and the 14 `clue-` lines for the treasure trail. The game ships the finished audio, so it works offline and never contacts AWS.

- **Settings** — `us-east-1`, `Engine=generative`, `VoiceId=Amy`, `LanguageCode=en-GB`, MP3 at 24 kHz, SSML with `<prosody rate='85%'>`. The `count` line has a 450 ms pause between its two sentences. The engine may speak a little differently each time, so the [original files](Amy/) are kept.
- **Changes** — `python3 art/source/Voice/make_voice.py art/source/Voice/Amy` trims the quiet, removes rumble and gives every line the same loudness. Then run **Zuppi → Rebuild sounds** in Unity.
- **Rights** — Amazon says speech can be [stored and redistributed](https://aws.amazon.com/polly/) at no extra cost. The [AWS service terms](https://aws.amazon.com/service-terms/) dated 4 December 2026 have a Polly section only for cloned voices, which this is not. This is a reading by Claude Code, not legal advice. Check the terms again before release.
- **Check** — A speech recognizer heard every word of all 29 lines correctly. It cannot judge warmth or tone.

A person's recordings can replace any line under the same file name.
