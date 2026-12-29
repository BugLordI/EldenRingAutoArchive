<script setup lang="ts">
import { computed, reactive, ref, shallowRef } from 'vue'
import { invoke, type Game, type SaveChoice, type SteamEntry } from '../bridge'
import { dialogError, dismiss, execute, game, job, open, report, shelf, tell } from '../archive'
import GameImage from './GameImage.vue'
import ToolButton from './ToolButton.vue'

const props = defineProps<{ adding: boolean }>()
const original = props.adding ? undefined : game.value
const form = reactive<Omit<Game,'count'|'running'>>({
  id: original?.id ?? 0,
  name: original?.name ?? '',
  save: original?.save ?? '',
  path: original?.path ?? '',
  exe: original?.exe ?? '',
  steamId: original?.steamId ?? '',
  cover: original?.cover ?? '',
  hero: original?.hero ?? '',
  patterns: original?.patterns ?? null,
  interval: original?.interval ?? 180,
  current: original?.current ?? null,
  auto: original?.auto ?? false,
  favorite: original?.favorite ?? false
})
const directories = [
  { key: 'save', title: '存档目录', hint: '选择游戏实际写入存档的目录' },
  { key: 'path', title: '备份目录', hint: '默认使用用户目录下的 AutoArchive\\Next\\游戏名' }
] as const
const program = { key: 'exe', title: '游戏程序（选填）', hint: '选择游戏运行时的 .exe 文件' } as const
const fields = props.adding ? [program, ...directories] : [...directories, program]
const importing = ref(false)
const steam = shallowRef<SteamEntry[]>()
const filter = ref('')
const steamId = ref('')
const steamImported = ref(false)
const manualAdd = computed(() => props.adding && !steamImported.value)
const custom = reactive({ name: false, cover: false })
const recognizing = ref(false)
const recognized = ref('')
const resolving = ref(false)
const saving = ref(false)
const choices = shallowRef<SaveChoice[]>([])
const chosen = ref(-1)
const installed = computed(() => steam.value?.filter(item =>
  item.name.toLocaleLowerCase().includes(filter.value.trim().toLocaleLowerCase())
))

async function showSteam() {
  importing.value = !importing.value
  if (!importing.value || steam.value) return
  dialogError.value = ''
  try {
    steam.value = await invoke('steam')
  } catch (error) {
    importing.value = false
    report(error)
  }
}

function chooseFolder() {
  const choice = choices.value[chosen.value]
  form.save = choice.folder
  form.patterns = choice.patterns
}

async function resolveSteam() {
  dialogError.value = ''
  resolving.value = true
  try {
    const details = await invoke('resolveSteam',{ steamId: steamId.value })
    Object.assign(form, {
      name: details.name, exe: details.exe, steamId: steamId.value,
      cover: details.cover, hero: details.hero, save: '', patterns: null
    })
    choices.value = details.locations
    chosen.value = choices.value.length ? 0 : -1
    if (choices.value.length) chooseFolder()
    steamImported.value = true
    importing.value = false
  } catch (error) {
    report(error)
  } finally {
    resolving.value = false
  }
}

async function resolveExe() {
  if (!manualAdd.value) return
  dialogError.value = ''
  recognized.value = ''
  form.exe = form.exe.trim().replace(/^"(.+)"$/, '$1')
  form.steamId = ''
  form.hero = ''
  if (!custom.name) form.name = ''
  if (!custom.cover) form.cover = ''
  if (!/\.exe$/i.test(form.exe)) return
  recognizing.value = true
  try {
    const details = await invoke('resolveExe', { exe: form.exe })
    form.exe = details.exe
    form.steamId = details.steamId
    form.hero = details.hero
    if (!custom.name) form.name = details.name
    if (!custom.cover) form.cover = details.cover
    recognized.value = details.name
  } catch (error) {
    report(error)
  } finally {
    recognizing.value = false
  }
}

function manualFolder() {
  chosen.value = -1
  form.patterns = null
}

async function browse(kind: 'save' | 'path' | 'exe' | 'cover') {
  dialogError.value = ''
  try {
    const result = await invoke('browse',{ kind })
    if (!result) return
    form[kind] = result
    if (kind === 'save') manualFolder()
    if (kind === 'cover') custom.cover = true
    if (kind === 'exe') await resolveExe()
  } catch (error) {
    report(error)
  }
}

async function save() {
  dialogError.value = ''
  saving.value = true
  const ok = await execute(invoke('saveGame', {
    ...form, name: form.name.trim(), path: form.path.trim(), exe: form.exe.trim(), save: form.save.trim(),
    patterns: form.patterns ? [...form.patterns] : null
  }))
  saving.value = false
  if (!ok) return
  if (props.adding) {
    shelf.query = ''
    shelf.favorites = false
  }
  dismiss()
  tell({ text: props.adding ? '游戏已添加' : '已保存游戏信息' })
}
</script>

<template>
  <section>
    <form id="game-form" @submit.prevent="save">
      <div class="game-head">
        <button type="button" title="选择封面" aria-label="选择封面" class="cover-pick" data-a="cover" @click="browse('cover')">
          <GameImage :file="form.cover" class="portrait" />
        </button>
        <div class="fill">
          <label for="g-name" class="field">游戏名称
            <input id="g-name" v-model="form.name" type="text" class="value" placeholder="输入游戏名称" required autocomplete="off"
                   @input="custom.name = !!form.name.trim()">
          </label>
          <div class="row cover-actions">
            <button type="button" @click="browse('cover')">{{ form.cover ? '更换封面' : '选择封面' }}</button>
            <button v-if="form.cover" type="button" @click="form.cover = ''; custom.cover = false">移除封面</button>
            <span class="fill"></span>
            <ToolButton v-if="adding" icon="game" data-a="steam" :aria-expanded="importing"
                        :disabled="resolving || recognizing" @click="showSteam">{{ importing ? '收起 Steam' : '从 Steam 选择' }}</ToolButton>
          </div>
        </div>
      </div>
      <div v-if="importing" class="steam-import">
        <p v-if="!steam" role="status">正在读取已安装的 Steam 游戏…</p>
        <p v-else-if="!steam.length" class="text">没有找到已安装的 Steam 游戏，可以手动填写。</p>
        <template v-else>
          <input v-model="filter" type="search" class="value" aria-label="搜索已安装的 Steam 游戏" placeholder="搜索已安装的 Steam 游戏"
                 :disabled="resolving" @keydown.enter.prevent>
          <select id="steam-games" v-model="steamId" aria-label="已安装的 Steam 游戏" class="value"
                  :disabled="resolving || recognizing || !installed?.length" @change="resolveSteam">
            <option disabled value="">{{ installed?.length ? '选择游戏' : '没有匹配的游戏' }}</option>
            <option v-for="item in installed" :key="item.id" :value="item.id">{{ item.name }}</option>
          </select>
          <small v-if="resolving" role="status">正在匹配游戏程序和存档目录…</small>
        </template>
      </div>
      <label v-if="choices.length" class="field" for="locations">匹配到的存档位置
        <select id="locations" v-model.number="chosen" class="value" @change="chooseFolder">
          <option :value="-1" disabled>手动指定目录</option>
          <option v-for="(location,i) in choices" :key="i" :value="i">{{ location.folder }}{{ location.patterns?.length ? ' · ' + location.patterns.join('，') : '' }}</option>
        </select>
      </label>
      <p v-else-if="steamImported && !form.save" class="text missing-folder">未匹配到存档位置。请先在游戏中保存一次，或手动选择存档目录。</p>
      <div v-for="field in fields" :key="field.key" class="field path-field">
        <label :for="'g-' + field.key">{{ field.title }}</label>
        <div class="row">
          <input :id="'g-' + field.key" v-model="form[field.key]" class="value fill" autocomplete="off" :title="form[field.key]"
                 :required="field.key === 'save'" :placeholder="field.hint" :aria-describedby="'hint-' + field.key"
                 :readonly="field.key === 'exe' && (recognizing || resolving)"
                 @input="field.key === 'save' && manualFolder()" @change="field.key === 'exe' && resolveExe()">
          <ToolButton class="outline" :data-a="'browse-' + field.key" :title="'选择' + field.title"
                      :disabled="field.key === 'exe' && (recognizing || resolving)" @click="browse(field.key)">浏览</ToolButton>
          <ToolButton v-if="original && field.key !== 'exe'" icon="folder" :title="'打开当前' + field.title"
                      :disabled="form[field.key] !== original[field.key]"
                      @click="execute(invoke('openFolder',{gameId:form.id,kind:field.key}))" />
        </div>
        <small v-if="field.key === 'save'" id="hint-save" class="muted wrap">备份范围 · {{ form.patterns?.length ? form.patterns.join('，') : '整个存档目录和子目录' }}</small>
        <small v-else-if="field.key === 'path'" id="hint-path" class="muted">请将备份保存在存档目录之外。</small>
        <small v-else-if="manualAdd" id="hint-exe" role="status" class="cut" :class="{good: recognized}" :title="recognized">
          {{ recognizing ? '正在识别游戏信息…' : recognized ? '已识别 · ' + recognized : '选择程序后自动识别游戏名称、封面和背景图。' }}
        </small>
        <small v-else id="hint-exe" class="muted">用于识别运行状态和截取游戏画面。请核对实际游戏进程。</small>
      </div>
    </form>
  </section>
  <footer>
    <ToolButton v-if="!adding" icon="trash" title="移除游戏" data-a="remove" :disabled="!!job" @click="open('remove')" />
    <div class="fill"></div>
    <ToolButton data-a="dismiss-modal" @click="dismiss">取消</ToolButton>
    <ToolButton type="submit" form="game-form" data-a="submit" class="primary" :disabled="saving || resolving || recognizing || !!job">
      {{ saving ? '正在保存…' : adding ? '添加游戏' : '保存' }}
    </ToolButton>
  </footer>
</template>
