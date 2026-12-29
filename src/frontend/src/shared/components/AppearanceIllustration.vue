<script setup>
import { computed, useId } from 'vue'

const props = defineProps({ pattern: String })

const id = useId()
const motif = 'var(--appearance-motif)'
const accent = 'var(--appearance-accent)'
const usesWash = computed(() => props.pattern === 'relief' || props.pattern === 'prism')
const ridge = 'M-145 26C-150-25-97-48-77-75S-6-121 26-103 35-73 75-74 153-42 142 0 117 41 89 60 53 116 3 109-20 86-68 85-142 67-145 26Z'

const fernLeaves = [
  { x: -12, y: -32, scale: 1, angle: -4 },
  { x: -28, y: -62, scale: .98, angle: -8 },
  { x: -43, y: -93, scale: .86, angle: -10 },
  { x: -56, y: -122, scale: .73, angle: -10 },
  { x: -65, y: -151, scale: .61, angle: -8 },
  { x: -71, y: -178, scale: .49, angle: -4 },
  { x: -74, y: -202, scale: .37, angle: 0 },
  { x: -75, y: -221, scale: .25, angle: 6 }
]
</script>

<template>
  <g>
    <defs>
      <radialGradient :id="`${id}-fade`" gradientUnits="userSpaceOnUse" cx="0" cy="0" r="1"
        :gradientTransform="usesWash
          ? 'translate(826 307) scale(705 445)' : 'translate(830 318) scale(810 570)'">
        <stop :offset="usesWash ? .24 : .19" stop-color="white" />
        <stop :offset="usesWash ? .71 : .65" stop-color="white" :stop-opacity="usesWash ? .65 : .68" />
        <stop offset="1" stop-color="white" stop-opacity="0" />
      </radialGradient>
      <mask :id="`${id}-mask`" maskUnits="userSpaceOnUse" x="0" y="0" width="960" height="420">
        <rect width="960" height="420" :fill="`url(#${id}-fade)`" />
      </mask>

      <linearGradient v-if="usesWash" :id="`${id}-wash`" x1="0" x2="1" y1=".2" y2=".8">
        <stop :stop-color="motif" stop-opacity=".13" />
        <stop offset=".6" :stop-color="motif" stop-opacity=".42" />
        <stop offset="1" :stop-color="accent" stop-opacity=".52" />
      </linearGradient>

      <g v-if="pattern === 'herbarium'" :id="`${id}-fern`">
        <path d="M4 14C-25-60-92-146-72-248" fill="none" stroke="currentColor" stroke-width="3.2" stroke-linecap="round" />
        <g v-for="leaf in fernLeaves" :key="leaf.y" :transform="`translate(${leaf.x} ${leaf.y}) rotate(${leaf.angle}) scale(${leaf.scale})`" fill="currentColor">
          <path d="M-1 0C-31-19-69-9-96-32c18 28 56 35 95 32Z" />
          <path d="M-4-6C10-31 51-43 71-65c-5 30-37 54-75 59Z" />
        </g>
        <path d="M-73-231c-12-16-10-33 1-45 5 16 6 27-1 45Z" fill="currentColor" />
      </g>

      <pattern v-if="pattern === 'terrazzo'" :id="`${id}-stones`" width="211" height="164" patternUnits="userSpaceOnUse"
        patternTransform="rotate(-11)">
        <path :fill="motif" opacity=".78" d="m13 20 18-4 9 13-8 15-15-4Zm105 76 15-14 26 8 3 20-19 12-21-4Zm-38 36 9-8 13 3 3 16-12 7-12-8Zm95 15 10-14 16 5 3 13-17 8Z" />
        <path :fill="motif" opacity=".35" d="m58 61 18-5 23 12-2 19-24 8-19-12Zm87-40 15-12 25 4 14 13-15 18-23 2Zm-18 130 11-10 16 9-7 10-13 1Z" />
        <path :fill="accent" opacity=".78" d="m94 18 8-14 16 5 4 11-12 9Zm71 46 14 8-4 16-14 1-5-12ZM20 121l9-18 19 3 11 19-13 20-22-6Z" />
        <path :fill="accent" opacity=".43" d="m10 75 12-8 10 11-10 7Zm101-19 9-9 13 7-2 12-14 2Zm83 57 8-7 9 9-6 6Z" />
      </pattern>

      <pattern v-if="pattern === 'stitches'" :id="`${id}-thread`" width="100" height="100" patternUnits="userSpaceOnUse"
        patternTransform="rotate(-12)">
        <path :stroke="motif" stroke-opacity=".81" fill="none" stroke-width="3.3" stroke-linecap="round"
          stroke-dasharray="8 6" d="M8 50h84M50 8v84M23 35V17h20m14 0h20v18m0 30v18H57m-14 0H23V65" />
        <path :stroke="accent" stroke-opacity=".8" fill="none" stroke-width="3.2" stroke-linecap="round"
          d="m8 10 6 6m72 0 6-6M8 90l6-6m72 0 6 6m-46-34 8-12" />
      </pattern>

      <template v-if="pattern === 'mist'">
        <radialGradient :id="`${id}-cool`">
          <stop :stop-color="motif" stop-opacity=".86" />
          <stop offset=".50" :stop-color="motif" stop-opacity=".52" />
          <stop offset="1" :stop-color="motif" stop-opacity="0" />
        </radialGradient>
        <radialGradient :id="`${id}-warm`">
          <stop :stop-color="accent" stop-opacity=".73" />
          <stop offset=".47" :stop-color="accent" stop-opacity=".40" />
          <stop offset="1" :stop-color="accent" stop-opacity="0" />
        </radialGradient>
      </template>
    </defs>

    <g :mask="`url(#${id}-mask)`">
      <g v-if="pattern === 'relief'" fill="none">
        <g transform="translate(756 308) rotate(-15) scale(1.17 .91)">
          <path :d="ridge" transform="scale(2.7)" :fill="`url(#${id}-wash)`" fill-opacity=".33" />
          <path v-for="index in 16" :key="index" :d="ridge" vector-effect="non-scaling-stroke"
            :transform="`scale(${.29 + .157 * index})`" :stroke="index % 5 === 0 ? accent : motif"
            :stroke-opacity="index % 5 === 0 ? .85 : .62" :stroke-width="index % 5 === 0 ? 1.35 : .72" />
        </g>
        <path :stroke="accent" opacity=".65" d="M757 269v15m-7-7h14m-116 60v10m-5-5h10" />
      </g>

      <g v-else-if="pattern === 'prism'">
        <path :fill="`url(#${id}-wash)`" d="M241 420 610 99 960 6v116L702 177 466 420ZM473 420l446-220 41 2v108l-251 110Z" />
        <path :fill="motif" fill-opacity=".26" d="m610 99 92 78 258-55V6ZM359 420l182-156 90 46-166 110Zm301 0 300-185v-34l-48 2-446 217Z" />
        <path fill="none" :stroke="motif" stroke-opacity=".52" stroke-width="2" d="M246 420 610 99l92 78M311 420 643 143l317-81M435 420l128-112m19-16 378-104M473 420l446-220 41 2M621 420l339-178M771 420l189-86" />
        <path fill="none" :stroke="accent" stroke-opacity=".86" stroke-width="3" d="M358 420l183-156 419-135m-284 291 284-146" />
      </g>

      <g v-else-if="pattern === 'cut-paper'">
        <path :fill="motif" opacity=".40" d="M262 420c53-44 84-103 157-120 67-17 144 7 177-64 20-48 27-96 77-112 35-12 63 10 86 42l104 254Z" />
        <path :fill="motif" opacity=".73" fill-rule="evenodd" d="M564 420c-14-74 63-106 129-125 43-12 62-43 53-85-11-42 12-80 52-91 37-10 59 3 88-30l74-75v406ZM758 365c-4 18 6 31 25 26 46-13 70-52 91-100-46 26-107 31-116 74ZM846 202c-18 23-8 44 11 41 27-4 42-29 49-62-24 1-45 2-60 21Z" />
        <path :fill="accent" opacity=".79" d="M472 420c17-67 56-87 103-75 15 4 17 21 1 30-29 15-31 26-31 45Zm297-289c15-23 8-50-9-59-13-8-56 6-71 22 28 7 56 17 80 37Zm135 265c-1-16 21-34 47-42l9-2v68h-42c-8-6-13-14-14-24Z" />
        <path :fill="motif" opacity=".66" d="M573 250c-12-21-37-32-64-20 6 22 37 37 64 20ZM875 88c14-24 43-33 69-22-15 18-34 30-69 22Z" />
      </g>

      <g v-else-if="pattern === 'herbarium'">
        <use :href="`#${id}-fern`" :style="{ color: motif }" opacity=".40" transform="translate(583 441) rotate(-29) scale(1.05)" />
        <use :href="`#${id}-fern`" :style="{ color: accent }" opacity=".55" transform="translate(741 447) rotate(39) scale(1.08)" />
        <use :href="`#${id}-fern`" :style="{ color: motif }" opacity=".83" transform="translate(815 445) rotate(8) scale(1.4)" />
        <use :href="`#${id}-fern`" :style="{ color: motif }" opacity=".57" transform="translate(928 452) rotate(50) scale(.95)" />
        <use :href="`#${id}-fern`" :style="{ color: accent }" opacity=".45" transform="translate(486 431) rotate(-21) scale(.57)" />
      </g>

      <rect v-else-if="pattern === 'terrazzo'" width="960" height="420" :fill="`url(#${id}-stones)`" />

      <g v-else-if="pattern === 'stitches'">
        <path :fill="motif" fill-opacity=".19" d="M285 420 659 184l301-65v301Z" />
        <path :fill="motif" fill-opacity=".22" d="m612 420 162-149 186-37v186Z" />
        <path :fill="`url(#${id}-thread)`" d="M285 420 659 184l301-65v301Z" />
        <path fill="none" :stroke="accent" stroke-opacity=".77" stroke-width="4" stroke-dasharray="8 9" stroke-linecap="round"
          d="M298 422 665 192l295-63m-330 291 148-142 182-36" />
      </g>

      <g v-else-if="pattern === 'stained-glass'" :stroke="motif" stroke-opacity=".73" stroke-width="3.2" stroke-linejoin="round">
        <path :fill="motif" fill-opacity=".19" d="M310 420c74-57 106-139 202-160 82-19 92-58 152-112 80-72 155-68 220-78l76-19v369Z" />
        <path :fill="motif" fill-opacity=".36"
          d="M512 260c105 11 160 74 215 160H505c27-39 32-101 7-160Zm152-112c64-14 135 3 203 69-48 14-103 37-146 76-30-51-49-91-57-145ZM960 250c-91 20-161 78-169 170h169Z" />
        <path :fill="accent" fill-opacity=".52" d="M506 420c46-58 113-116 215-127 9 37 5 77-12 127Zm215-127c24-23 67-62 146-76 30 33 43 72 47 90-81-11-148 12-204 113 12-57 17-92 11-127Z" />
        <path :fill="accent" fill-opacity=".30" d="M867 217c-5-53 3-103 17-147l76-19v199c-27-16-69-27-93-33Z" />
        <path fill="none" d="M360 420c56-43 106-57 171-53m-59-86c122 34 184 19 249 12m-32-165c28 42 57 75 90 111m47-157c-2 47 12 87 41 135m47 90 46 57" />
      </g>

      <g v-else-if="pattern === 'mist'">
        <ellipse cx="640" cy="331" rx="410" ry="153" :fill="`url(#${id}-cool)`" transform="rotate(-16 640 331)" />
        <ellipse cx="828" cy="322" rx="244" ry="152" :fill="`url(#${id}-warm)`" transform="rotate(-27 828 322)" />
        <ellipse cx="939" cy="163" rx="245" ry="119" :fill="`url(#${id}-cool)`" opacity=".77" transform="rotate(27 939 163)" />
        <ellipse cx="568" cy="449" rx="321" ry="124" :fill="`url(#${id}-warm)`" opacity=".48" transform="rotate(9 568 449)" />
      </g>
    </g>
  </g>
</template>
