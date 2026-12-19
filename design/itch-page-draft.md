# Proscribed Palimpsest — itch.io page (draft)

---

## A body, a memory and a world that doesn't exist yet

*Proscribed Palimpsest* is a narrative RPG made of glyphs, about a stranger who wakes under a tree
remembering nothing about themselves. What you remember, what your body can bear, and what your
many minds agree to think about are the game.

It is a slow, systemic, unforgiving game. Death is permanent. A rulebook explains every number.
Most of what happens is decided by dice and anatomy, not by a story written in advance.

---

## Every moon is a world

A run starts in a sky of stars. **383 moons** hang in it, each a world with a name that is the same
for every player. Click one and that world is generated from it: terrain, climate, settlements,
the people in every house down to their names and belongings.

- **A history, not a backdrop.** Each world simulates a thousand years of its own past within a fixed
  imperial lore: realms rise and break up, rulers succeed one another, wars start, faiths are
  adopted, and some faiths are *proscribed*. Nothing is written into the past after the fact.
- **Peoples.** Each world has between four and twelve human peoples, each with its own look, naming
  style, homeland and its own balance of body strengths. One people sees well and tires fast,
  another is strong and slow-witted.
- **Money is history too.** Every realm mints its own coinage, and foreign coin is worth less to a
  trader. Prices aren't written by hand: they come from what an item is made of, how well it is made,
  what it does and how rare it is. Breaking a thing down never pays more than making it.

---

## No classes, no stat sheet: organs

You build a character by spending your people's **50 points over 28 organ parts** that have room
for 93. Eyes, tongue, heart, backbone, hands, pineal gland. Every number in the game is read from
one of them. Your backbone decides how much you carry and how fast you act in a fight. Your ears
decide who strikes first. Your heart decides how many companions follow you and how long you live.

You begin knowing **one thing: your childhood recollection**. The game opens in the dark on
fragments of a first memory, unnamed until you look at them. Each fragment you take up closes
the others for good. Everything else is learned by doing: hundreds of *modi mentis* (ways of
perceiving, thinking, acting, speaking, fighting, wanting), each anchored to the organs that
carry it.

---

## Simulated, down to the bile

- **Anatomy and wounds.** A wound strikes an organ. A bad enough one switches it off, along with
  every skill that rests on it.
- **Humors.** Liver, stomach, lungs and spleen each keep a queue of 49 humors. Effort burns
  them. A damaged organ makes black bile, and when every queue is black, you die. A humor can also
  be spent to change a die you have already rolled.
- **Memory.** What you learn lands in a working memory that forgets its oldest entry when it is full.
  You keep a skill by moving it into long-term memory. You also forget whole places: the map of
  a village fades, and the shortcuts you had learned there go with it.
- **Travel and time.** The world is a sphere of cells. Mountains cost twelve days a cell, plains five,
  and every crossing costs heat and can bring an encounter. Everyone ages with the calendar, you
  included, and dies at the end of a lifespan set by the heart.
- **Crafting, trade and work** run on the same materials and units as prices do, so the economy can't
  be farmed for free money.

---

## Thinking is the gameplay

Your character is not one voice but many. Every *modus mentis* is a mind with its own character, its
own picture and its own voice. Each one notices what it cares about and refuses what it doesn't.

Inside a place, everything happens on its map. You click what is there to **observe** it, one mind
**thinks** of something to do with it, and another **carries it out**. The chain grows as a visible
tree of thoughts under the map: observation, deliberation, act, outcome. That chain **is** the roll.
Your dice pool is the sum of the levels of the minds that took part, plus any tool. Each step costs
attention points (*noetic points*), so a visit is a budget of thought.

A local language model writes what each mind sees and says, in its own voice, and the minds can
read it aloud. **The model decides nothing.** Which mind answers, whether it refuses, how willing
it is and how the dice fall are all computed by the game, by rules you can read in the manual. The
prose changes from run to run, but the rules stay the same.

---

## Information

- **Runs offline, on your machine.** It ships with **Gemma 4 E4B** (a ~5 GB GGUF file) served by
  llama.cpp. There is no account, no cloud and no API key. It runs on CPU, and a GPU (Vulkan: NVIDIA,
  AMD or Intel) makes it much faster. The download is large because the model is inside it.
- **Bring your own model.** Replace `models/model.gguf` with any GGUF you like. The game re-detects your
  hardware and warns that the model isn't the one it expects. The writing was tuned on small
  models, so results with another model may vary.
- **Windows and Linux.** Builds for both, plus the full rules manual as a PDF.
- **Free demo.** It's the full game, limited to three runs.
- **Early access.** [TODO: what is there now, what is planned, how long, price]. Updates come out as
  numbered *Volumes*, each with a changelog. The current one is *Volume 8 – About Cogitographia*.
- **Contact.** [TODO: email / Discord / itch comments]. Bug reports are welcome. The game writes a
  crash report you can attach.
