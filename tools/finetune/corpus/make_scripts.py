"""Writes the playground playthroughs that collect the fine-tuning corpus, and the flags each runs with.

A playthrough boots into one location type at one hour, then plays cycles of look -> think -> act ->
read the outcome, over every kind of element (things, people, ways), with the minds the popups
offer picked by position (a different position each cycle, so wills and general minds both speak).
Under --playground no model is asked: every choice is a seeded draw, every text is the neutral line,
and --record-rewrites keeps each request the game built. A command that does not apply in the state
the draw left (nothing to think about, no act waiting) reports an error and the script moves on.

    python tools/finetune/corpus/make_scripts.py [--runs 240]   # scripts/ and runs.tsv
    bash tools/finetune/corpus/run_corpus.sh                       # plays them, -j parallel

Location types and hours rotate so every registered factory is visited at several hours; the
seed changes the world, the protagonist and the kit.
"""
import argparse, os, random

HERE = os.path.dirname(os.path.abspath(__file__))

TYPES = ("plain forest cave mountain peak coast desert jungle canyon glacier snowfield"
         " sea_ice hot_steppe cold_steppe farm pasture ranch sheepfold stable burg fort hamlet townlet"
         " village city citadel port palace castle fortress temple monastery mine sanctuary"
         " burial_field pyramid wreck ruin vineyard wheat_field apple_orchard olive_grove rice_paddy"
         " mushroom_cellar tea_garden commandery imperial_school imperial_temple").split()
PERIODS = "dawn morning noon afternoon evening dusk night".split()

BOOT = """wait
click menu New
wait mode ProtagonistCreation 20
click continue
wait mode WorldView 60
travel here
wait mode LocationInteraction 60
advance 12 30
"""


# Leave and come back: a failed act refills nothing, and a member with no noetic point left can only
# leave. Re-entry hands back a full pool, and the place is rebuilt at its own hour.
REENTER = """click exit
wait mode WorldView 60
travel here
wait mode LocationInteraction 60
advance 12 30
"""


def cycle(rng):
    kind = rng.choice(["thing", "thing", "thing", "person", "way", "hostile"])
    strat = "fail" if rng.random() < 0.3 else "succeed"
    return f"""strategy {strat}
click observe {kind}
choose {rng.randrange(6)}
advance 12 30
click think last
choose {rng.randrange(6)}
advance 12 30
click act 0
advance 12 30
click continue
advance 12 30
click continue
advance 12 30
click continue
advance 12 30
"""


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--runs", type=int, default=240)
    ap.add_argument("--cycles", type=int, default=30)
    a = ap.parse_args()
    out = os.path.join(HERE, "scripts")
    os.makedirs(out, exist_ok=True)
    rows = []
    for n in range(a.runs):
        rng = random.Random(1000 + n)
        t = TYPES[n % len(TYPES)].replace("_", " ")
        period = PERIODS[(n // len(TYPES) + n) % len(PERIODS)]
        seed = 100 + n
        name = f"c{n:03d}"
        body = BOOT + "".join(cycle(rng) + (REENTER if i % 3 == 2 else "") for i in range(a.cycles)) + "quit\n"
        open(os.path.join(out, name + ".cli"), "w").write(body)
        flags = (f'--playground --debug --skip-childhood --seed {seed} --no-encounters --auto-dialogue '
                 f'--location-type "{t}" --location-id {n} --period {period}')
        rows.append(f"{name}\t{flags}")
    open(os.path.join(HERE, "runs.tsv"), "w").write("\n".join(rows) + "\n")
    print(len(rows), "scripts")


if __name__ == "__main__":
    main()
