# Zuppi — Product Requirements Document (PRD)

**Version:** 1.3  
**Status:** Initial product specification  
**Product:** Zuppi  
**Category:** Educational adventure game  
**Target platforms:** iOS and Android  
**Target age:** 6–12  
**Initial markets:** Azerbaijan and international markets

---

## 1. Product vision

Zuppi is a mobile 3D adventure game where children explore imaginative worlds, interact with characters, complete missions, solve puzzles, and learn school subjects and foreign languages through play.

Unlike conventional educational applications, Zuppi places learning inside a persistent adventure experience. Children are not presented with a sequence of disconnected exercises. They discover things, help characters, solve problems, and gradually unlock new places and experiences.

Zuppi combines two equally important educational areas:

- **School learning:** Mathematics, reading, writing, science, logic and other curriculum-based subjects.
- **Language learning:** Korean initially, with the architecture designed to support additional languages.

The platform supports different learning levels, curricula and individual learning objectives.

### Product promise

Every child should be able to enjoy the adventure, regardless of their current academic level or learning pace.

### Product principles

1. Game quality comes first. The experience must be enjoyable even when a child is not actively completing a lesson.
2. Learning must be meaningful, measurable and educationally sound.
3. Children progress at their own pace.
4. Learning activities adapt to individual knowledge, not just age or school grade.
5. Accessibility and sensory preferences are core product features.
6. Parents retain control over learning objectives and settings.
7. AI supports learning but does not control the entire experience.
8. The product must respect children's privacy and avoid manipulative engagement mechanics.

## 2. Target audience

### Primary audience

Children aged 6–12.

The experience should accommodate different reading abilities, academic levels, attention patterns, learning preferences and motor abilities.

### Secondary audience

Parents and guardians who want to support their children's education, reinforce school subjects, introduce foreign languages, identify concepts needing practice, follow learning progress and configure an appropriate experience.

### Educational contributors

- Primary school teachers.
- Curriculum specialists.
- Language educators.
- Learning-support and special-education professionals.
- Child-development and accessibility specialists.

These contributors should participate in content validation and product testing.

## 3. Platforms and technical targets

### Supported platforms

- Android phones and tablets.
- iPhones and iPads.

The product should use a shared Unity game client rather than separate native game implementations. A web-based parent dashboard should be developed independently.

### Initial technical targets

- Landscape orientation for the main game experience.
- Third-person 3D camera.
- Target 60 FPS on supported devices.
- Stable 30 FPS fallback on lower-performance devices.
- Scalable rendering quality.
- Efficient asset loading and memory usage.
- Offline access to downloaded educational activities.
- Progress synchronization when connectivity returns.
- Support for a defined range of mid-tier Android devices.

The minimum supported devices and operating-system versions must be established through performance testing before release.

## 4. Core product structure

Zuppi consists of five main product components.

### 4.1 Game client

The primary experience where children create and customize an avatar, explore the game world, meet characters, accept missions, solve educational challenges, collect rewards and unlock new areas.

### 4.2 Learning engine

A dedicated system responsible for organizing educational concepts, tracking knowledge and mastery, selecting appropriate activities, adjusting difficulty, identifying concepts needing reinforcement and scheduling reviews.

The learning engine must be independent of the game world and presentation layer.

### 4.3 AI companion

An in-game character that can explain unfamiliar concepts, provide hints, offer alternative explanations, give examples and help children understand mistakes.

AI responses must be age-appropriate, context-aware and restricted to the educational experience.

### 4.4 Parent dashboard

A separate interface where parents can create and manage child profiles, select curricula and subjects, set learning objectives, assign topics for additional practice, review learning progress and configure accessibility preferences.

### 4.5 Content management system

An internal system for creating, reviewing, validating and publishing educational content. It should support curriculum definitions, subjects, topics, learning objectives, activities, missions, questions, answers, hints, explanations, difficulty levels, translations, audio references and educational review/approval.

## 5. Game world requirements

### 5.1 Central hub — Zuppi Village

Zuppi Village is the main persistent environment and the central point from which children access different educational worlds.

Required features:

- Player home.
- Companion's home.
- World portals.
- Mission board.
- Character customization area.
- Collection museum.
- Garden or building area.
- Central meeting area.

The village should gradually become more interesting as the child progresses.

### 5.2 Enchanted Forest

Primary world for the initial playable release.

Educational focus:

- Mathematics.
- Numbers and operations.
- Patterns.
- Logical reasoning.
- Problem-solving.

The environment should contain interactive objects, characters, paths, puzzles and mission locations.

### 5.3 Knowledge Castle

Future world focused on reading, writing, grammar, reading comprehension, general knowledge and science.

### 5.4 Korean World

A dedicated environment or mission area for Korean-language learning.

Initial content:

- Hangul recognition.
- Consonants and vowels.
- Syllable construction.
- Listening recognition.
- Basic vocabulary.
- Simple words and expressions.

### 5.5 Inventor's Workshop

Future world focused on science, engineering concepts, creativity, experimentation, cause and effect and basic physical principles.

Worlds should be independently expandable and should not require changes to the underlying learning engine.

## 6. Avatar and character requirements

### 6.1 Player avatar

Children must be able to create and customize their own character.

Customization should include hairstyles, hair colors, skin tones, facial features, clothing, shoes, hats, backpacks and accessories.

Additional customization options can be unlocked through normal gameplay. Customization should be inclusive and avoid stereotypical representations.

### 6.2 Zuppi companion

Zuppi is the recognizable companion character.

The companion should accompany the player, introduce missions, explain objectives, offer optional hints, react to discoveries, celebrate achievements and help introduce educational concepts.

The companion should have a consistent personality and visual identity. Its presence must not become intrusive; children should be able to explore without constant interruptions.

## 7. Gameplay requirements

### 7.1 Main gameplay loop

**Explore → Discover → Learn → Solve → Reward → Progress.**

### 7.2 Missions

Every mission should have a narrative context, a clear objective, an educational objective where applicable, an appropriate difficulty level, optional hints, a completion condition, a feedback mechanism and a reward or progression outcome.

Not every exploration activity needs to contain an educational exercise.

### 7.3 Mission duration

Initial design assumption: most educational missions should take approximately 3–7 minutes. This is a design target to validate with children, not a mandatory time limit.

### 7.4 Progression

Zuppi must maintain two independent progression systems.

**Adventure progression**
- World discovery.
- Mission completion.
- Collectibles.
- Customization.
- Environment improvements.
- Unlockable locations.

**Learning progression**
- Concept understanding.
- Skill development.
- Independent problem-solving.
- Knowledge retention.
- Successful application in different contexts.

A child should not lose adventure progress because they struggle with a learning activity.

## 8. Educational requirements

### 8.1 Curriculum support

The system must support:

- Azerbaijani national curriculum.
- International curriculum frameworks.
- General skills-based learning.
- Parent-selected learning objectives.

Exact international frameworks remain to be selected.

### 8.2 Individual learning levels

School grade and actual knowledge level must be treated independently.

For example, a child in grade five might study grade-five reading, practice grade-three mathematics and learn beginner Korean. The system must support this combination.

### 8.3 Educational content model

Each educational concept should contain:

- Subject.
- Curriculum.
- Grade or learning level.
- Topic.
- Concept.
- Learning objective.
- Prerequisites.
- Difficulty.
- Activity definitions.
- Assessment criteria.
- Correct answers.
- Common mistakes.
- Hints.
- Explanations.
- Examples.
- Review requirements.

### 8.4 Multiple teaching approaches

The same learning objective should be teachable through different experiences. For example, multiplication can be introduced through collecting groups of objects, feeding animals, repairing a bridge, arranging resources or solving a visual puzzle.

This allows the system to vary presentation without changing the educational objective.

### 8.5 Korean learning requirements

The initial Korean curriculum must cover:

1. Consonant recognition.
2. Vowel recognition.
3. Consonant and vowel combinations.
4. Hangul syllable block construction.
5. Listening and sound recognition.
6. Basic vocabulary.
7. Reading simple words.
8. Everyday expressions in later stages.

Korean-language content must be reviewed by a qualified Korean-language educator. Pronunciation examples should use curated recordings from reliable native speakers rather than relying exclusively on generated audio.

## 9. Adaptive learning requirements

The learning engine should use a transparent, deterministic progression model initially.

It must consider correct answers, incorrect answers, types of mistakes, number of attempts, use of hints, independent completion, delayed review results, knowledge retention and preferred presentation formats.

The engine should be able to recommend the next concept, reinforce prerequisites, adjust difficulty, offer alternative explanations, schedule review activities and identify concepts that may need additional practice.

The system must not treat speed as the primary measure of ability. It must not diagnose medical or developmental conditions, estimate intelligence, or provide clinical recommendations.

## 10. Accessibility requirements

Accessibility must be integrated into the core game architecture.

Required capabilities:

- Adjustable text size.
- Subtitles.
- Audio and text instructions.
- Reduced visual effects.
- Reduced animation.
- Independent sound and music controls.
- Simplified interface.
- One clear next action.
- Optional hints.
- Pause and resume at any time.
- No loss of progress when leaving an activity.
- Alternative interaction methods where practical.
- Adjustable sensory settings.

The game must not require children to remain physically still or perform repetitive movements. Involuntary vocalizations or movements must never cause penalties.

Avoid punitive streaks, forced repetition, time pressure for ordinary learning, shame-based feedback, compulsive reward loops, flashing effects and startling audio.

## 11. AI requirements

AI should be divided into four services.

### AI Companion

Provides contextual explanations, hints and examples.

### AI Content Studio

Assists educators and content authors in creating lessons, exercises, questions, explanations, difficulty variations, translations and mission drafts.

AI-generated content must pass human review before publication.

### Parent Intelligence

Produces understandable summaries of strengths, topics needing practice, learning progress, retention and recommended learning activities. It must not produce medical or diagnostic conclusions.

### AI orchestration

A provider-independent service should manage AI requests, prompts, safety policies, caching, logging and usage limits.

Core gameplay must remain functional without an active AI connection.

## 12. Parent dashboard requirements

### Parent account

- Secure registration and authentication.
- Parent profile.
- Multiple child profiles.
- Separate settings for each child.

### Learning configuration

Parents should be able to select curriculum, grade, subjects, learning objectives, topics requiring extra practice and specific learning missions.

### Progress reporting

The dashboard should show subjects studied, topics covered, concepts understood, concepts requiring reinforcement, independent completion, progress over time and retention after review.

Reports must be clear and constructive.

### Parental controls

- Sensory preferences.
- Optional play and learning limits.
- Profile management.
- Privacy settings.
- Data access and deletion controls.

## 13. Privacy and child safety

The product must be designed around child privacy.

Requirements:

- Parent-controlled account management.
- No public child profiles.
- No public messaging.
- No unrestricted social interaction.
- Minimal personal data collection.
- Secure communication.
- Appropriate data retention and deletion.
- Separation of parent and child permissions.
- Safe AI interaction.
- No child-targeted advertising.

Applicable legal requirements must be assessed for every launch market, including relevant child privacy and data protection legislation.

## 14. Non-functional requirements

### Performance

Responsive touch interaction, smooth camera movement, efficient rendering, controlled memory usage, fast loading between areas, and asset streaming and management.

### Reliability

Automatic local progress persistence, recovery after unexpected termination, safe synchronization, conflict handling for offline progress and graceful handling of network failures.

### Security

Server-side validation of important progress events, no unrestricted database credentials in the game client, secure authentication, appropriate authorization, encrypted network communication and protected parent information.

### Maintainability

Modular game systems, content-driven educational activities, clear interfaces between components, automated tests, documented architecture and reusable assets and gameplay systems.

## 15. Proposed technical architecture

### Game client

The selected foundation is Unity 6.7 LTS with C# and the Universal Render Pipeline. See [project setup](TECHNICAL_ARCHITECTURE.md#editor-and-project-setup) for the exact editor patch and Input System configuration. Use Animator for character animation. Evaluate Cinemachine and Addressables as their use cases arise.

### Backend

- TypeScript services.
- PostgreSQL.
- Supabase as a potential initial platform for authentication, database and storage.
- Server-side APIs.
- Offline synchronization.

### Parent application

- Next.js.
- TypeScript.
- Responsive web interface.

### AI infrastructure

- Provider-independent orchestration.
- Controlled prompt templates.
- Structured outputs.
- Caching.
- Safety validation.
- Human-reviewed educational content.

### Architecture approach

Start with a modular monolith rather than microservices. The game client, learning engine, AI services, parent application and content management should have clear logical boundaries.

The exact deployment architecture and service boundaries will be detailed in the Technical Architecture document.

## 16. MVP scope

### MVP milestone 1 — Playable vertical slice

- One small, freely explorable section of the Enchanted Forest.
- One customizable avatar.
- Zuppi as a companion with scripted help and one mission NPC.
- Third-person movement.
- Mobile controls.
- One complete mission, **Repair the Bridge**, as specified in [GDD §15](GDD.md#15-mvp-gameplay-content).
- One offline mathematics activity about equal groups, with two difficulty levels and optional hints.
- One predictable reward, independent of first-try success or hint use.
- Local persistence of avatar, interrupted activity, mission, learning result and reward.

The entire mission must work on first launch in airplane mode with bundled content. Include accessible controls, text and audio instructions, reduced stimulation and pause/resume in this slice. Broader settings and parent configuration follow in milestone 2.

On 26 December 2026 the creator added a second activity to this slice, a [reading treasure trail](GDD.md#the-treasure-trail-walkthrough) across the repaired bridge. It works offline and follows the same rules for help and rewards.

Goal: prove the core gameplay experience and the Unity development workflow.

### MVP milestone 2 — Educational MVP

- Zuppi Village.
- Enchanted Forest.
- Mathematics activities.
- Reading activities.
- Beginner Korean module.
- Basic adaptive learning.
- Mission and reward systems.
- Parent dashboard.
- Sensory settings.
- Offline learning activities.

### MVP milestone 3 — Expanded release

- More missions.
- More environments.
- Expanded educational content.
- AI companion.
- AI content authoring.
- Multiple curricula.
- Additional languages.
- Broader device support.

## 17. Out of scope for the initial release

- Multiplayer.
- Public chat.
- Competitive PvP.
- Huge open worlds.
- Unrestricted procedural world generation.
- Live unrestricted AI voice conversations.
- User-generated public content.
- Complex combat systems.
- Child-targeted advertising.
- Loot boxes and randomized paid rewards.

## 18. Success metrics

### Educational outcomes

- Improvement in concept understanding.
- Delayed knowledge retention.
- Ability to solve new problems using learned concepts.
- Independent activity completion.
- Reduced reliance on hints over time.

### Product quality

- Child enjoyment and voluntary return.
- Mission completion without unnecessary frustration.
- Control responsiveness.
- Technical stability.
- Performance across target devices.

### Parent outcomes

- Parent understanding of learning progress.
- Ability to configure learning objectives.
- Perceived usefulness of progress reports.
- Confidence in safety and privacy.

Time spent in the application must not be treated as the primary measure of product success.

## 19. Open decisions

1. Which international curriculum frameworks should be supported first?
2. Should the first public release be Android-first or simultaneous Android and iOS?
3. Which countries and languages should be included at launch?
4. What minimum device specifications should be supported?
5. What is the final monetization model?
6. Should Korean pronunciation recording be optional in the first release?
7. Which educational age band should receive the deepest initial content coverage?
8. What parent dashboard features are essential for the first release?

---

## Version history

- **1.3** — Added the reading treasure trail to milestone 1.
- **1.2** — Confirmed Unity 6.7 LTS with URP for the game client.
- **1.1** — Selected Repair the Bridge for milestone 1 and clarified offline play, recovery and accessibility. Launch decisions in §19 remain open.
- **1.0** — Initial product baseline.
