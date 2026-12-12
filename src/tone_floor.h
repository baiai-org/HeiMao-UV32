/* The chip's sub-audible detector floor, and the low-pass that keeps a quiet channel from looking like a tone.
 *
 * REG_68 bit 15 clear means "a reading", the low 13 bits are Hz x 20.65. With nothing sent the reading wanders:
 * on one radio it has been seen at 78.1 Hz (0x064E) and at 107.3 Hz (0x08A7), and 107.3 is 0.1 Hz from the
 * standard 107.2 tone, so a single remembered value was not enough and one reading anywhere near a standard
 * tone is not proof of anything.
 *
 * So the firmware samples the reading while the squelch is shut AND no carrier is there, keeps up to four of
 * them in a ring, and only calls a value "floor" once it has been seen twice: a genuine tone that happens to
 * match one stray reading is then still usable. Everything here is plain integer work on one register value,
 * which is why it lives in a header and is covered by tests/test_tone_floor.c. */
#ifndef WAVEX_TONE_FLOOR_H
#define WAVEX_TONE_FLOOR_H
#include <stdint.h>
#define TONE_FLOOR_SLOTS 4u
static uint16_t tone_idle[TONE_FLOOR_SLOTS];
static uint8_t tone_idle_hits[TONE_FLOOR_SLOTS];
static uint8_t tone_idle_n, tone_idle_i;

/* One look at REG_68 taken with the squelch shut and no carrier. Anything else (a reading while a signal is
   there) must not come here, or a strong station whose tone does not match the RX code would be learned as
   noise. */
static void tone_floor_sample(uint32_t r68)
{
    uint32_t v = r68 & 0x1FFFu;
    uint32_t i = 0;
    if ((r68 & 0x8000u) || !v)
        return;
    for (; i < tone_idle_n; i++)
        if (tone_idle[i] == v)
            break;
    if (i == tone_idle_n) {                        /* a new one: take the next slot of the ring */
        i = tone_idle_i;
        tone_idle[i] = (uint16_t)v;
        tone_idle_hits[i] = 0;
        tone_idle_i = (uint8_t)((i + 1u) & (TONE_FLOOR_SLOTS - 1u));
        if (tone_idle_n < TONE_FLOOR_SLOTS)
            tone_idle_n++;
    }
    if (tone_idle_hits[i] < 255u)
        tone_idle_hits[i]++;
}

/* Is this raw REG_68 value one the quiet channel is known to sit on? One sighting is not enough. */
static uint8_t tone_floor_is(uint32_t v)
{
    for (uint32_t i = 0; i < tone_idle_n; i++)
        if (tone_idle_hits[i] >= 2u && tone_idle[i] == v)
            return 1;
    return 0;
}
#endif
