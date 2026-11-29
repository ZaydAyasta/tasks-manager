<script setup>
import { useId } from 'vue'
import { appearanceColors } from '../appearance'

defineProps({ pattern: String, palette: String })

const id = useId()
const tint = 'var(--appearance-motif)'
const accent = 'var(--appearance-accent)'
const hexagon = 'M-48 0-24-42h48L48 0 24 42h-48Z'
const ceramicCells = [
  { column: 6, row: 4, fill: .08 },
  { column: 8, row: 2, fill: .06 },
  { column: 8, row: 5, fill: .14 },
  { column: 9, row: 3, fill: .11 },
  { column: 10, row: 4, fill: .23 },
  { column: 11, row: 3, fill: .16 },
  { column: 11, row: 4, fill: .04, glazed: true },
  { column: 12, row: 4, fill: .14 },
  { column: 12, row: 5, fill: .25 }
]
const bamboo = [
  { x: 447, angle: 15, scale: .68, opacity: .28 },
  { x: 548, angle: 21, scale: .89, opacity: .28 },
  { x: 681, angle: -9, scale: .95, opacity: .4 },
  { x: 805, angle: 11, scale: 1.13, opacity: .35 },
  { x: 941, angle: -12, scale: 1.07, opacity: .44 },
  { x: 622, angle: 13, scale: .77, opacity: .54 },
  { x: 753, angle: 8, scale: 1.03, opacity: .62, highlight: true },
  { x: 888, angle: 23, scale: .91, opacity: .52 }
]

function contour(index) {
  const offset = index * 14
  return `M ${31 + index * 23} 436 C ${244 + offset} 362 322 ${119 + offset} ${545 + index * 7} ${175 + offset} C 711 ${211 + offset} 830 ${239 + offset} 969 ${50 + offset * .64}`
}
</script>

<template>
  <div class="appearance-art" :data-pattern="pattern" :style="appearanceColors(palette)" aria-hidden="true">
    <svg v-if="pattern !== 'plain'" class="appearance-drawing" viewBox="0 0 960 420" preserveAspectRatio="xMaxYMax meet" focusable="false">
      <defs v-if="['seigaiha', 'asanoha', 'kikko'].includes(pattern)">
        <radialGradient v-if="pattern === 'kikko'" :id="`${id}-fade`" cx="0" cy="0" r="1"
          gradientUnits="userSpaceOnUse" gradientTransform="translate(850 420) scale(680 400)">
          <stop offset=".16" stop-color="white" />
          <stop offset=".63" stop-color="white" stop-opacity=".59" />
          <stop offset="1" stop-color="white" stop-opacity="0" />
        </radialGradient>
        <linearGradient v-else :id="`${id}-fade`" gradientUnits="userSpaceOnUse" x1="160" y1="28" x2="845" y2="367">
          <stop offset=".1" stop-color="white" stop-opacity="0" />
          <stop offset="1" stop-color="white" />
        </linearGradient>
        <mask :id="`${id}-mask`" maskUnits="userSpaceOnUse" x="0" y="0" width="960" height="420">
          <rect width="960" height="420" :fill="`url(#${id}-fade)`" />
        </mask>
        <pattern v-if="pattern === 'seigaiha'" :id="`${id}-tile`" width="144" height="84" patternUnits="userSpaceOnUse">
          <path :fill="tint" fill-opacity=".09" d="M0 42A36 36 0 0 1 72 42A36 36 0 0 1 144 42V84H0Z" />
          <g fill="none" :stroke="tint" stroke-opacity=".58" stroke-width="2">
            <path d="M0 42a36 36 0 0 1 72 0m-62 0a26 26 0 0 1 52 0m-42 0a16 16 0 0 1 32 0m20 0a36 36 0 0 1 72 0m-62 0a26 26 0 0 1 52 0m-42 0a16 16 0 0 1 32 0" />
            <path d="M36 84a36 36 0 0 1 72 0m-62 0a26 26 0 0 1 52 0m-42 0a16 16 0 0 1 32 0M0 48a36 36 0 0 1 36 36M0 58a26 26 0 0 1 26 26m82 0a36 36 0 0 1 36-36m-26 36a26 26 0 0 1 26-26" />
          </g>
          <path fill="none" :stroke="accent" stroke-opacity=".62" stroke-width="2" d="M54 83a18 18 0 0 1 36 0M0 68a16 16 0 0 1 16 16m112 0a16 16 0 0 1 16-16" />
        </pattern>
        <pattern v-else-if="pattern === 'asanoha'" :id="`${id}-tile`" width="144" height="125" patternUnits="userSpaceOnUse">
          <path fill="none" :stroke="tint" stroke-opacity=".57" stroke-width="2"
            d="M0 0H144M0 62.5H144M0 125H144M0 0 72 125 144 0M0 125 72 0 144 125M0 0 36 21 72 0 108 21 144 0M0 62.5 36 21V104L0 62.5M144 62.5 108 21V104l36-41.5M36 104l36 21 36-21M72 0v125M0 125l36-21 36-41.5 36 41.5 36 21M36 21l36 41.5L108 21" />
          <path :fill="accent" fill-opacity=".49" d="M72 58l4.5 4.5L72 67l-4.5-4.5Z" />
        </pattern>
        <pattern v-else :id="`${id}-tile`" width="144" height="84" patternUnits="userSpaceOnUse">
          <path fill="none" :stroke="tint" stroke-opacity=".43" stroke-width="1.75" d="M-12 42 12 0h48l24 42-24 42H12L-12 42M84 42h48l24-42M132 42l24 42" />
        </pattern>
      </defs>
      <defs v-else-if="pattern === 'kumo'">
        <linearGradient :id="`${id}-mist`" gradientUnits="userSpaceOnUse" x1="290" y1="130" x2="940" y2="400">
          <stop :stop-color="tint" stop-opacity=".02" />
          <stop offset="1" :stop-color="tint" stop-opacity=".20" />
        </linearGradient>
      </defs>
      <defs v-else-if="pattern === 'take'">
        <g :id="`${id}-spray`">
          <path fill="none" :stroke="tint" stroke-width="1.6" d="M0 0Q63-25 131-79" />
          <path :fill="tint" d="M17-8C19-26 27-41 40-52 38-32 29-16 17-8ZM32-15C54-20 77-13 91-1 68-3 46-4 32-15ZM48-24C50-49 63-62 79-73 74-55 63-38 48-24ZM68-35C96-42 119-34 135-22 111-20 91-23 68-35ZM80-43C84-67 98-83 115-94 110-74 96-57 80-43ZM102-58C125-67 146-64 163-59 142-50 120-51 102-58ZM117-67C129-89 149-98 171-109 156-91 138-75 117-67Z" />
        </g>
      </defs>

      <template v-if="pattern === 'fluid'">
        <path :fill="tint" fill-opacity=".09" d="M71 420C255 367 335 119 560 179S821 257 960 76V420Z" />
        <path :fill="tint" fill-opacity=".09" d="M279 420C441 347 462 215 659 253S864 271 960 153V420Z" />
        <path v-for="index in 10" :key="index" :d="contour(index - 1)" fill="none"
          :stroke="index === 7 ? accent : tint"
          :stroke-opacity="index === 7 ? '.64' : '.38'"
          :stroke-width="index === 7 ? 3.5 : 2" />
      </template>
      <template v-else-if="['seigaiha', 'asanoha'].includes(pattern)">
        <rect width="960" height="420" :fill="`url(#${id}-tile)`" :mask="`url(#${id}-mask)`" />
      </template>
      <g v-else-if="pattern === 'kikko'" :mask="`url(#${id}-mask)`">
        <rect width="960" height="420" :fill="`url(#${id}-tile)`" />
        <g v-for="cell in ceramicCells" :key="`${cell.column}-${cell.row}`"
          :transform="`translate(${36 + cell.column * 72} ${42 + cell.row * 84 - cell.column % 2 * 42})`">
          <path :d="hexagon" :fill="tint" :fill-opacity="cell.fill" />
          <path v-if="cell.fill >= .14" d="M-48 0 0-8 48 0 24 42h-48Z" :fill="tint" fill-opacity=".085" />
          <path v-if="cell.glazed" :d="hexagon" fill="none" :stroke="accent" stroke-opacity=".67" stroke-width="2.65" />
        </g>
      </g>
      <template v-else-if="pattern === 'kumo'">
        <g :fill="`url(#${id}-mist)`" :stroke="tint" stroke-width="1.8">
          <path stroke-opacity=".23" d="M471 206h118c22 0 34-8 40-23 14-34 57-44 85-18 9-39 54-60 91-48 21 7 38 24 48 45 25-21 63-14 83 9h94v117H505c-25 0-28-26 0-26h83c21 0 21-21 0-21H470c-29 0-28-35 1-35Z" />
          <path stroke-opacity=".30" d="M304 300h190c29 0 29-30 2-30h-34c-30 0-29-34 2-34h83c21 0 33-9 40-24 16-31 57-38 84-13 19-32 64-46 99-30 19 8 34 24 42 43 22-19 58-18 78 4 8 9 19 14 33 14h111v223H421c-28 0-29-65 0-65h62c26 0 25-28 0-28H305c-48 0-48-60-1-60Z" />
          <path stroke-opacity=".39" d="M417 395h147c31 0 31-28 4-28h-26c-28 0-30-32-1-32h117c20 0 31-7 38-20 18-32 56-39 84-18 22-36 71-45 103-22 16 11 27 24 35 41 21-11 43-8 59 3h60v126H416c-38 0-36-50 1-50Z" />
        </g>
        <g fill="none" stroke-linecap="round">
          <path :stroke="tint" stroke-opacity=".24" stroke-width="2" d="M391 173h152q18 0 27-12M454 185h55m201-68h25q16 0 24-12M311 324h130m-83 12h74M564 350h92q29 0 41-17" />
          <path :stroke="accent" stroke-opacity=".59" stroke-width="2.8" d="M699 319c17-31 55-37 81-16 19-30 61-42 91-23" />
        </g>
      </template>
      <template v-else-if="pattern === 'musubi'">
        <path v-for="index in 8" :key="index" :transform="`translate(${index * 22} ${-index * 7})`"
          fill="none" :stroke="index === 5 ? accent : tint" :stroke-width="index === 5 ? 3 : 13"
          :stroke-opacity="index === 5 ? '.68' : '.23'"
          d="M232 451 582 152Q626 117 672 154l237 217q31 29 75 29h168" />
        <path v-for="index in 4" :key="`cross-${index}`" :transform="`translate(${index * 20} ${index * 9})`"
          fill="none" :stroke="tint" stroke-width="9" stroke-opacity=".28" d="M572 420 839 176q31-29 64-7l125 93" />
      </template>
      <template v-else-if="pattern === 'origami'">
        <path :fill="tint" fill-opacity=".10" d="M224 420 708 152 960 52v368Z" />
        <path :fill="tint" fill-opacity=".18" d="M407 420 708 152 593 420Z" />
        <path :fill="tint" fill-opacity=".26" d="M593 420 708 152 960 369v51Z" />
        <path :fill="tint" fill-opacity=".08" d="M708 152 960 52v317Z" />
        <path fill="none" :stroke="tint" stroke-opacity=".37" stroke-width="2" d="M407 420 708 152 593 420M708 152l252 217" />
        <path fill="none" :stroke="accent" stroke-opacity=".67" stroke-width="3" d="M224 420 708 152 960 52" />
      </template>
      <template v-else-if="pattern === 'take'">
        <g v-for="stem in bamboo" :key="stem.x" :opacity="stem.opacity"
          :transform="`translate(${stem.x} 465) rotate(${stem.angle}) scale(${stem.scale})`">
          <path fill="none" :stroke="tint" stroke-width="4.3" stroke-linecap="round"
            d="M0 0Q-19-151 0-295q5-35 9-73M-12-85l12-1m-13-73 12-1m-8-73h12m-3-62 11 1" />
          <path v-if="stem.highlight" fill="none" :stroke="accent" stroke-width="3.2" stroke-linecap="round"
            d="M-5-234q1-28 5-61l7-57" />
          <use :href="`#${id}-spray`" opacity=".7" transform="translate(-6 -233) rotate(-12) scale(-.76 .82)" />
          <use :href="`#${id}-spray`" opacity=".61" transform="translate(-7 -159) rotate(7) scale(.80 .69)" />
          <use :href="`#${id}-spray`" opacity=".49" transform="translate(-7 -85) rotate(10) scale(-.67 .66)" />
          <use :href="`#${id}-spray`" opacity=".66" transform="translate(0 -295) rotate(-11) scale(.58 .67)" />
        </g>
      </template>
    </svg>
  </div>
</template>
