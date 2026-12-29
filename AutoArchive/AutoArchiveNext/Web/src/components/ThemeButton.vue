<script setup lang="ts">
import { settings, switchTheme } from '../archive'
import ToolButton from './ToolButton.vue'
</script>

<template>
  <ToolButton data-a="theme" :icon="settings.theme === 'dark' ? 'sun' : 'moon'"
              :title="settings.theme === 'dark' ? '切换到浅色模式' : '切换到深色模式'" @click="switchTheme" />
</template>
