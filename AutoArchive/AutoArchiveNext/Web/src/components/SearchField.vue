<script setup lang="ts">
import Icon from './Icon.vue'

const text = defineModel<string>({ required: true })
defineProps<{ id: string; placeholder: string }>()
</script>

<template>
  <label class="find">
    <Icon name="search" :size="16" />
    <input v-model="text" :id="id" type="search" :aria-label="placeholder" :placeholder="placeholder" autocomplete="off">
  </label>
</template>
