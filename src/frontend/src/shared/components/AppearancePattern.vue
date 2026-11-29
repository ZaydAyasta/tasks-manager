<script setup>
import { useId } from 'vue'
import { appearanceColors } from '../appearance'

defineProps({ pattern: String, palette: String })

const id = useId()
const tint = 'var(--appearance-motif)'
const accent = 'var(--appearance-accent)'

function contour(index) {
  const offset = index * 14
  return `M ${31 + index * 23} 436 C ${244 + offset} 362 322 ${119 + offset} ${545 + index * 7} ${175 + offset} C 711 ${211 + offset} 830 ${239 + offset} 969 ${50 + offset * .64}`
}
</script>

<template>
  <div class="appearance-art" :data-pattern="pattern" :style="appearanceColors(palette)" aria-hidden="true">
    <svg v-if="pattern !== 'plain'" class="appearance-drawing" viewBox="0 0 960 420" preserveAspectRatio="xMaxYMax meet" focusable="false">
      <defs v-if="['seigaiha', 'asanoha', 'kikko'].includes(pattern)">
        <linearGradient :id="`${id}-fade`" gradientUnits="userSpaceOnUse" x1="160" y1="28" x2="845" y2="367">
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
          <path :fill="tint" fill-opacity=".19" d="M12 0H60L84 42 60 84H12L-12 42Z" />
          <path fill="none" :stroke="tint" stroke-opacity=".47" stroke-width="2" d="M12 0H60L84 42 60 84H12L-12 42ZM84 42h48l24-42M132 42l24 42" />
        </pattern>
      </defs>

      <template v-if="pattern === 'fluid'">
        <path :fill="tint" fill-opacity=".09" d="M71 420C255 367 335 119 560 179S821 257 960 76V420Z" />
        <path :fill="tint" fill-opacity=".09" d="M279 420C441 347 462 215 659 253S864 271 960 153V420Z" />
        <path v-for="index in 10" :key="index" :d="contour(index - 1)" fill="none"
          :stroke="index === 7 ? accent : tint"
          :stroke-opacity="index === 7 ? '.64' : '.38'"
          :stroke-width="index === 7 ? 3.5 : 2" />
      </template>
      <template v-else-if="['seigaiha', 'asanoha', 'kikko'].includes(pattern)">
        <rect width="960" height="420" :fill="`url(#${id}-tile)`" :mask="`url(#${id}-mask)`" />
        <path v-if="pattern === 'kikko'" fill="none" :stroke="accent" stroke-width="2.8" stroke-opacity=".65"
          d="M804 294h48l24 42-24 42h-48l-24-42Z" />
      </template>
      <template v-else-if="pattern === 'kumo'">
        <path :fill="tint" fill-opacity=".11" :stroke="tint" stroke-opacity=".32" stroke-width="2" d="M208 420h752V251h-62c-10-48-64-65-107-39-21-57-94-68-129-20-40-51-119-35-132 23h-79c48 0 57 54 10 54H328c-49 0-49 48 0 48h49c29 0 29 35-4 35H248c-59 0-62 44-40 68Z" />
        <path :fill="tint" fill-opacity=".14" :stroke="tint" stroke-opacity=".36" stroke-width="2" d="M425 420h535V292h-48c-13-47-75-62-108-23-30-52-103-46-125 3H573c32 0 27 37-8 37H445c-42 0-44 39-2 39h52c31 0 32 33 0 33h-40c-28 0-30 27-30 39Z" />
        <path fill="none" :stroke="accent" stroke-opacity=".57" stroke-width="3" d="M573 372h125c21-37 81-42 109-6 27-42 85-51 122-10h47" />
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
        <g v-for="index in 8" :key="index" :transform="`translate(${294 + index * 79} ${176 - index * 15 + index % 3 * 27}) rotate(16)`">
          <path fill="none" :stroke="index === 6 ? accent : tint" :stroke-opacity="index === 6 ? '.68' : '.42'"
            stroke-width="4" d="M0-15v365M-5 48H5m-10 56h10m-10 57h10m-10 57h10" />
          <path :fill="tint" fill-opacity=".23" d="M0 49C-23 15-50 14-81-1-54 38-32 47 0 49ZM0 79C23 45 49 44 78 31 61 69 36 81 0 79ZM0 108C-28 74-56 76-83 63-58 100-29 110 0 108ZM0 141C26 109 56 109 87 94 68 128 39 142 0 141ZM0 181C-24 146-55 145-82 133-61 175-30 183 0 181ZM0 220C23 187 51 181 77 169 66 208 30 223 0 220Z" />
        </g>
      </template>
    </svg>
  </div>
</template>
