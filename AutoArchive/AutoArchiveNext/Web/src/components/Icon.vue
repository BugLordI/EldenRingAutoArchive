<script setup lang="ts">
import { icons, type IconName } from '../icons'

withDefaults(defineProps<{ name: IconName; size?: number; filled?: boolean }>(), { size: 18 })
</script>

<template>
  <svg aria-hidden="true" :width="size" :height="size" viewBox="0 0 24 24" stroke="currentColor"
       stroke-linejoin="round" stroke-linecap="round" stroke-width="1.75" :fill="filled ? 'currentColor' : 'none'">
    <path :d="icons[name]" />
  </svg>
</template>
