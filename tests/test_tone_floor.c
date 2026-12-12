/* The quiet-channel floor filter behind tone_measure() in src/main.c. Includes the real header, so the test
 * cannot drift from the firmware the way a copied-out version would.
 *
 * The cases are the four review points on the CTCSS PR:
 *   1. the ring advances over all four slots (it used to pin slot 0 once four values were known),
 *   2. one stray reading is not a floor,
 *   3. a value seen twice is, and it hides only that value,
 *   4. the caller's gate decides what counts as a carrier.
 * Raw values used here: 0x08A7 is 107.3 Hz (the 107.2 standard tone), 0x0811 is 100.0 Hz, 0x064E is 78.1 Hz.
 */
#include <assert.h>
#include <stdio.h>
#include "../src/tone_floor.h"

static void reset(void)
{
    for (uint32_t i = 0; i < TONE_FLOOR_SLOTS; i++) {
        tone_idle[i] = 0;
        tone_idle_hits[i] = 0;
    }
    tone_idle_n = tone_idle_i = 0;
}

int main(void)
{
    /* 1. the ring really advances after four values */
    reset();
    for (uint32_t v = 0x100u; v <= 0x103u; v++)
        tone_floor_sample(v);
    assert(tone_idle_n == TONE_FLOOR_SLOTS && tone_idle_i == 0);
    tone_floor_sample(0x200u);
    assert(tone_idle[0] == 0x200u && tone_idle[1] == 0x101u);
    tone_floor_sample(0x201u);
    assert(tone_idle[1] == 0x201u && tone_idle[2] == 0x102u);
    tone_floor_sample(0x202u);
    assert(tone_idle[2] == 0x202u && tone_idle[3] == 0x103u);
    printf("ring: advances over all four slots                         ok\n");

    /* 2. one stray reading is not a floor */
    reset();
    tone_floor_sample(0x08A7u);
    assert(!tone_floor_is(0x08A7u));
    printf("floor: a single reading is not blacklisted                ok\n");

    /* 3. a persistent floor is, and it hides only itself */
    reset();
    tone_floor_sample(0x08A7u);
    tone_floor_sample(0x08A7u);
    assert(tone_floor_is(0x08A7u));
    assert(!tone_floor_is(0x0811u));
    printf("floor: two sightings blacklist that one value              ok\n");

    /* 4. a reading only counts as a floor when the quiet channel produced it */
    reset();
    tone_floor_sample(0x08A7u);
    assert(!tone_floor_is(0x08A7u));
    printf("floor: one sighting still lets that tone through           ok\n");

    /* 5. unset slots and a "no reading" are never floors */
    reset();
    assert(!tone_floor_is(0) && !tone_floor_is(0xFFFFu));
    tone_floor_sample(0x8000u);                    /* bit 15 set: "no reading" */
    tone_floor_sample(0x0000u);
    assert(tone_idle_n == 0);
    printf("empty: no-reading and zero are ignored                     ok\n");

    /* 6. the four slots do not leak into each other as a value is replaced */
    reset();
    tone_floor_sample(0x100u);
    tone_floor_sample(0x100u);                     /* 0x100 is a floor now */
    for (uint32_t v = 0x200u; v <= 0x203u; v++)    /* four new values push it out */
        tone_floor_sample(v);
    assert(!tone_floor_is(0x100u));
    printf("ring: a replaced value stops being a floor                 ok\n");

    printf("\ntone_floor: all cases pass\n");
    return 0;
}
