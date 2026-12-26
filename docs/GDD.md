# Zuppi — Game Design Document (GDD)

**Version:** 1.3<br>
**Status:** Initial game design specification  
**Genre:** 3D educational adventure  
**Platform:** Mobile  
**Camera:** Third-person  
**Art direction:** Premium stylized 3D animated-film aesthetic  
**Target age:** 6–12

---

## 1. Game concept

Zuppi is an adventure game set in a colorful world filled with interesting characters, mysterious places, interactive objects and educational challenges.

The player controls a customizable child character accompanied by a friendly creature named Zuppi.

Together, they explore different environments, help inhabitants, discover hidden places and solve problems.

The player gradually discovers that knowledge is one of the most powerful tools in this world. Mathematics helps repair bridges, reading reveals clues, science explains mysterious events, and language skills allow communication with new characters.

The educational activities should feel like natural parts of the adventure. The game should never feel like a collection of school tests.

## 2. Core experience pillars

Use these four questions when reviewing a playable scene. A child who takes the long way round should still have a story to tell.

| Pillar | What the child might say | What to look for in the forest |
| --- | --- | --- |
| Adventure | “I want to explore this world.” | Does the fork invite a detour to the ferns even if the child walks past the keeper? |
| Companionship | “I care about Zuppi.” | Does the child notice Zuppi turning toward the clearing and have room to follow or go their own way? |
| Discovery | “I enjoy learning new things.” | Can the child see how the grouped planks on the board become a way across the river, including after guided help? |
| Belonging | “This is my little world, and I want to come home.” | Can the child recognize their chosen explorer, the patch on their bag and the crossing they helped restore on return? |

Learning and accessibility apply across all four pillars. Give every learning activity a clear objective, constructive feedback and more than one way forward. A child can ask for help, use quieter settings, express themselves through their explorer and earn the same adventure reward. Keep [learning evidence](LEARNING_ARCHITECTURE.md) separate from adventure progress.

## 3. World design

### 3.1 Zuppi Village

Zuppi Village is the player's home base. It should be warm, welcoming and visually memorable.

Important locations:

**Player's House**  
A customizable personal space where the player can change outfits, display collected objects, review discoveries and interact with the companion.

**Zuppi's House**  
The companion's personal location. It provides opportunities for character interaction and small narrative moments.

**Portal Plaza**  
A central area containing portals to available worlds. Each portal should have a distinct visual identity.

**Mission Board**  
Displays available missions and optional activities.

**Collection Museum**  
Shows objects, discoveries and collectibles obtained during adventures.

**Customization Shop**  
Allows children to spend earned in-game currency on cosmetic items.

**Garden**  
A gradual progression area where children can build, plant and customize their own space.

The village should evolve as the player unlocks new features.

#### The explorer's home

*Future design study for the village.* See the [daylight and rainy home](VISUAL_DIRECTION.md#the-feeling-of-coming-home). In the first milestone, the child returns to the forest and recognizes their own patch and the bridge they repaired.

Imagine coming back with Zuppi after helping the keeper. The child drops the backpack beside the desk. A little wooden bridge sits below the map. Through the round window they can see the same winged clock they passed on the way in.

- **Souvenirs.** Try a model of a crossing the child remembers. Let them choose whether to display it. Every way of finishing the repair deserves the same keepsake. Keep scores and empty checklist slots off the shelf.
- **Personalization.** Let the child rearrange a shelf, choose a quilt or change outfits. Keep the map, window and wardrobe easy to find. Zuppi could have a seed bed beside the wardrobe when visiting. The separate companion home remains part of the village concept.
- **A changing view.** Try rain on the glass, lights in the village or a newly sketched path on the map. Keep familiar landmarks and controls in place. Let the child enjoy a quiet, still room with effects reduced.
- **Bedtime.** A child could settle Zuppi into the moss cushion and say goodnight. Make the moment optional and skippable. Saving and stopping work anywhere. There is no bedtime deadline, missed-visit penalty or need to care for Zuppi on a schedule.

### 3.2 Enchanted Forest

The Enchanted Forest is the first fully developed world.

Visual characteristics:

- Colorful vegetation.
- Large stylized trees.
- Interesting paths.
- Small rivers and bridges.
- Hidden clearings.
- Friendly creatures.
- Interactive environmental objects.

Educational focus: mathematics, counting, addition and subtraction, multiplication, patterns, logic and spatial reasoning.

**Repair the Bridge** is the [first playable mission](#15-mvp-gameplay-content). A forest settlement needs its supply route back. The player finds the missing materials and uses equal groups to work out how many planks will repair the crossing.

### 3.3 Knowledge Castle

A visually distinctive environment containing libraries, laboratories, towers and interactive learning spaces.

Educational focus: reading, writing, grammar, vocabulary, reading comprehension and science.

### 3.4 Korean World

An imaginative environment inspired by Korean language and culture.

It should introduce Korean through characters, signs, objects, dialogue, interactive puzzles and sound recognition.

The world must avoid becoming a simplistic collection of cultural stereotypes. Its environments and references should be developed with appropriate cultural and educational review.

### 3.5 Inventor's Workshop

A creative environment for experimentation. Children can assemble simple mechanisms, test cause and effect, experiment with materials, solve engineering puzzles and discover basic scientific principles.

## 4. Player character

The player creates a character at the beginning of the game. The character should be expressive, friendly and visually appealing.

### Customization

Initial options:

- Several hairstyles.
- Different hair colors.
- Multiple skin tones.
- Facial variations.
- Clothing sets.
- Shoes.
- Hats.
- Backpacks.

Additional items can be unlocked through exploration and mission rewards.

### Animation requirements

The avatar should support idle, walking, running, turning, jumping, interacting, celebrating, thinking and reacting to discoveries.

Animations should feel natural and expressive rather than overly exaggerated.

## 5. Zuppi companion

Zuppi is the game's central mascot and emotional guide.

The character should be recognizable from its silhouette alone.

Its personality is curious, friendly, playful, encouraging, occasionally humorous and interested in discovering things.

### Companion behavior

Zuppi can follow the player, react to discoveries, point toward important objects, introduce characters, comment on the environment, offer optional hints and celebrate mission completion.

### Companion animation states

- Idle.
- Following.
- Curious.
- Excited.
- Thinking.
- Surprised.
- Encouraging.
- Celebrating.

### Companion interaction

The player should be able to interact with Zuppi at appropriate moments. The companion should not interrupt exploration continuously or pressure the player to complete activities.

## 6. Camera and movement

### Camera

Third-person camera positioned behind and slightly above the player.

Requirements:

- Smooth follow.
- Controlled camera rotation.
- Collision avoidance.
- Appropriate framing.
- Smooth transitions.
- Adjustable sensitivity where appropriate.

The camera should prioritize comfort and visibility. Avoid unnecessary camera shake and aggressive movement.

### Movement

The player should be able to walk, run, turn, jump, interact with objects, enter specific locations and trigger contextual actions.

### Mobile controls

**Left side:** Virtual movement joystick.  
**Right side:** Contextual interaction button.

Additional controls may include a jump button, camera control, mission indicator and pause/settings button.

Tap-to-move or assisted navigation should be considered as an alternative for children who find joystick controls difficult.

The interface should be configurable and kept minimal.

## 7. Gameplay systems

### 7.1 Exploration

Exploration should be rewarding even without completing a mission.

Children can discover hidden collectibles, interesting objects, new characters, secret locations, environmental interactions and optional activities.

There should be no requirement to complete every optional activity.

### 7.2 Interaction

Interactive objects should have clear visual and contextual feedback.

Examples include doors, signs, characters, collectibles, puzzle objects, mission locations and environmental mechanisms.

Interactions should be simple and consistent.

### 7.3 Mission system

Missions provide structure to the adventure.

Each mission should contain:

1. Introduction.
2. Objective.
3. Exploration or preparation.
4. Educational activity where relevant.
5. Completion feedback.
6. Reward.

Missions may be main story missions, educational missions, exploration missions, optional discovery activities or collection missions.

### 7.4 Educational activity system

Educational activities should be reusable gameplay components.

**Mathematics**
- Counting objects.
- Number matching.
- Addition and subtraction.
- Multiplication groups.
- Pattern recognition.
- Logical sequences.

**Reading**
- Word matching.
- Reading clues.
- Sentence construction.
- Comprehension questions.
- Vocabulary discovery.

**Korean**
- Letter recognition.
- Listen and identify.
- Build a syllable.
- Match sound to symbol.
- Match words to images.
- Read simple words.

Activities should support multiple difficulty levels and visual presentations.

### 7.5 Reward system

Rewards should encourage discovery and celebrate progress.

Possible rewards include coins, clothing, accessories, decorative objects, collectibles, museum exhibits, garden items and new areas.

Rewards should be predictable and earned through meaningful participation.

Avoid loot boxes, gambling-like mechanics, punitive streaks and random reward systems. Children should not be required to achieve perfect scores to receive ordinary mission rewards.

## 8. Progression design

Progression should be based on discovery and learning.

### Adventure progression

Unlock new portals, environments, missions, customization options, collection items and personal-space decorations.

### Educational progression

The learning engine tracks concepts introduced, concepts practiced, concepts mastered, concepts needing reinforcement and retention after review.

The two progression systems must remain independent. A child who struggles with multiplication should still be able to enjoy exploration, discover collectibles and make progress in other areas.

## 9. Learning integration examples

### Example 1 — Mathematics: Repair the bridge

A bridge needs several groups of wooden planks. The player helps a character calculate how many planks are needed.

**Learning objective:** Multiplication and grouping.  
**Gameplay:** Explore, collect, calculate, construct.

### Example 2 — Reading: The hidden message

A character discovers a mysterious note. The player reads clues and matches them with objects in the environment.

**Learning objective:** Reading comprehension.  
**Gameplay:** Exploration, reading, object discovery.

### Example 3 — Korean: The village signs

The player encounters unfamiliar signs. Zuppi introduces a Hangul character, demonstrates its sound and helps the player identify it in the environment.

**Learning objective:** Hangul recognition and sound association.  
**Gameplay:** Discover, listen, identify, interact.

### Example 4 — Logic: The forest mechanism

A mechanism requires objects to be arranged in a particular pattern.

**Learning objective:** Sequence and pattern recognition.  
**Gameplay:** Experiment, identify the pattern, solve the puzzle.

## 10. User interface and experience

### Exploration interface

Keep the interface minimal. Show only what the player needs: movement controls, interaction control, current objective and pause/settings.

### Learning interface

When an educational activity begins, transition into a focused presentation.

Requirements:

- One task at a time.
- Clear instructions.
- Large interactive elements.
- Readable text.
- Optional audio.
- Optional hints.
- Immediate constructive feedback.

The player should be able to return to the adventure without losing progress.

### Settings

Provide controls for music volume, sound effects, voice volume, text size, subtitles, animation intensity, visual effects, camera sensitivity and control preferences.

## 11. Visual direction

### Overall aesthetic

Premium stylized 3D animated-film quality.

The visual direction should emphasize friendly character design, expressive faces, soft appealing shapes, rich environments, warm lighting, carefully composed colors, readable silhouettes and detailed but uncluttered scenes.

The aim is a polished, recognizable original art direction rather than imitation of an existing animation studio or game.

### Environment style

Environments should feel imaginative and inviting. Use rounded architectural forms, oversized environmental details, distinctive landmarks, layered vegetation, interesting lighting and rich but controlled color palettes.

### Character style

Characters should be expressive and readable at mobile screen sizes. Avoid overly complex geometry that makes animation or mobile performance unnecessarily expensive.

### Technical art direction

Use Unity URP as the rendering foundation. Prioritize efficient materials, reusable shaders, level-of-detail systems, optimized textures, efficient lighting, baked lighting where appropriate and reusable environment assets.

## 12. Audio direction

Audio should make the world feel alive without becoming distracting.

Components include background music, environmental ambience, interaction sounds, character sounds, educational pronunciation recordings and optional voice instructions.

Music and effects must have independent volume controls. All essential information must remain accessible without audio.

Korean pronunciation should use carefully curated recordings.

## 13. Narrative direction

The narrative should be light, welcoming and discovery-oriented.

The player and Zuppi gradually explore the world and meet characters who need help.

There should be no dark or frightening themes that could make the experience uncomfortable for the target age group.

Storytelling should be delivered through short conversations, environmental storytelling, character interactions, mission introductions and discoveries.

Avoid long mandatory dialogue sequences.

## 14. Accessibility and sensory design

The game should offer configurable experiences.

### Reduced stimulation

- Less animation.
- Fewer visual effects.
- Reduced sound effects.
- Reduced background music.
- Simplified interface.

### Learning support

- Audio instructions.
- Written instructions.
- Repeated explanations on request.
- Optional hints.
- Alternative examples.
- Short activities.
- Pause and resume.

### Interaction support

- Larger controls.
- Forgiving interaction zones.
- Alternative navigation.
- No unnecessary reaction-time challenges.
- No requirement for repetitive physical movements.

The child should never be penalized for involuntary movements or sounds.

## 15. MVP gameplay content

The first playable vertical slice should contain:

**Environment:** One small section of the Enchanted Forest.

**Characters:** One customizable player avatar, one Zuppi companion and one non-player character.

**Gameplay:** Third-person movement, camera control, object interaction, one complete mission named **Repair the Bridge**, one educational activity and one reward.

**Educational activity:** Find the total number of planks in equal groups. Offer two difficulty levels and optional hints. The child can finish the mission with help. Track learning evidence separately from mission completion.

**Persistence:** Save avatar selection, mission state, unfinished activity, earned reward and basic learning activity results locally. Resume without losing a discovery, repeating an answered question or duplicating the reward.

This vertical slice should prove that the core experience is enjoyable before the team expands the world or educational content.

### Repair the Bridge walkthrough

The mission choice is settled. These story beats, props and reward are a playtest proposal. See the [UX specification](UX_SPECIFICATION.md) for screen behavior and the [learning architecture](LEARNING_ARCHITECTURE.md) for scoring.

1. **Discover.** From the trailhead the player can see the broken crossing and a path that curves back to the same bank. Zuppi follows. A fern clearing on the loop offers a quiet discovery even if the player never accepts the mission.
2. **Meet.** The bridge keeper needs help getting supplies across. The player may help now or walk away. The keeper remains available.
3. **Find.** Follow the loop to a covered stack of tied planks. One interaction uncovers the wood and marks it ready. Finding it before speaking to the keeper counts.
4. **Plan.** At the near end of the bridge, lay out the bundles on a work board. Choose a plan, then count the planks independently or with Zuppi. The two plans are alternatives for one repair.
5. **Build.** The player chooses to place the planks. The crossing becomes walkable, the keeper thanks the player and a stitched bridge patch appears on the backpack. The child can cross immediately or revisit the clearing.

Leaving the board keeps the current plan. The near-bank loop stays open throughout. The new crossing leads to the [treasure trail](#the-treasure-trail-walkthrough).

### The treasure trail walkthrough

The creator chose this second activity on 26 December 2026, after a child built the bridge in under a minute and asked what came next. It adds reading to the same forest. The clue wording and difficulty are a proposal for an educator.

1. **Notice.** Across the bridge, a rolled note sticks out of the basket. The path splits around a bent tree. One side passes three little doors and the other follows the river past stone animals. Both reach a clearing with a view of the waterfall.
2. **Choose.** The child can read the note or just explore. Every door, stone and leaf pile has something small to say, with or without a clue.
3. **Read.** Each clue is one or two short sentences about one place among three that look alike, such as “Open the round door with a bird on top.”
4. **Look.** The right place opens and gives the next clue. A wrong place points to the word that did not fit. **Listen**, **Hint** and **Show me** are always there.
5. **Find.** The third clue leads to a chest under the leaves. The first treasure also brings a second patch for the backpack.

There are three trails of three clues, each a little harder to read, with a winged lantern, a river shell and a silver bell at the end. After each treasure the child can follow the next note or stop. Opened doors and chests stay open.

## 16. Future gameplay expansion

After the initial release:

- More forest areas.
- More complex missions.
- Knowledge Castle.
- Expanded Korean World.
- Inventor's Workshop.
- Additional characters.
- More customization.
- More educational activity types.
- Additional languages.
- More sophisticated companion behavior.

Multiplayer and public social features are not part of the current roadmap.

## 17. Game design acceptance criteria

The vertical slice is ready for evaluation when:

1. The player can move naturally through the environment.
2. The camera follows without uncomfortable behavior.
3. Interactions are understandable.
4. The companion behaves consistently.
5. The mission has a clear beginning and ending.
6. The educational activity works without network connectivity.
7. The child receives constructive feedback.
8. Progress persists after closing and reopening the game.
9. The game runs acceptably on the agreed target device.
10. Children can enjoy exploring even when they do not complete the educational challenge.

---

## Version history

- **1.3** — Added the treasure trail across the bridge.
- **1.2** — Connected the four experience pillars to the forest walkthrough and added the future home study. The first mission, learning objective and accessibility commitments stay the same.
- **1.1** — Selected Repair the Bridge, specified one equal-groups activity and added a proposed playable route and recovery behavior.
- **1.0** — Initial game design baseline.
