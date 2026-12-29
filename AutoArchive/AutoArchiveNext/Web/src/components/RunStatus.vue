<script setup lang="ts">
defineProps<{ running: boolean }>()
</script>

<template>
  <span class="tag" :class="running ? 'live' : 'muted'">
    <i class="lamp"></i>{{ running ? '运行中' : '未运行' }}
  </span>
</template>
