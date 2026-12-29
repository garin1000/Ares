<script lang="ts">
  import type { PlayerState } from '../lib/types';
  import { api } from '../lib/api';
  import { t } from '../lib/i18n';
  import Icon from '../lib/Icon.svelte';
  import VolumeSlider from '../lib/VolumeSlider.svelte';

  let { data }: { data: PlayerState } = $props();

  const activeTitles = $derived(
    data.modes.flatMap((m) => m.elements).filter((e) => data.activeElements.includes(e.id)).map((e) => e.title),
  );

  const images = $derived(data.images);
  const imageScreens = $derived(images?.screens.filter((s) => s.selectable) ?? []);
  // the player finds the chosen screen also after the monitors moved (other id): trust its flag
  const selectedScreen = $derived(imageScreens.find((s) => s.selected));
  // the chosen screen may be unplugged or show the Player's window now: it stays chosen
  const chosenScreenMissing = $derived(!!images?.screen && !selectedScreen);
  const screenValue = $derived(selectedScreen?.id ?? images?.screen ?? '');

  let showImagesBox: HTMLInputElement | undefined = $state();

  function screenLabel(width: number, height: number, name: string): string {
    return `${name || t('imageScreen')} (${width} × ${height})`;
  }

  // no event follows a failed request: show the player's state again
  async function setShowImages(box: HTMLInputElement) {
    if (!(await api.setImageDisplay(box.checked))) box.checked = images?.enabled ?? false;
  }

  async function setImageScreen(select: HTMLSelectElement) {
    // the box, not the state: a toggle's event may not have arrived yet
    const enabled = showImagesBox?.checked ?? images?.enabled ?? false;
    if (!(await api.setImageDisplay(enabled, select.value))) select.value = screenValue;
  }
</script>

<section class="card">
  <h2>{t('nowPlaying')}</h2>
  <p class="music-title">{data.music?.longTitle || data.music?.title || t('nothingPlaying')}</p>
  <div class="transport">
    <button onclick={api.previous} aria-label={t('previous')} title={t('previous')}><Icon name="previous" size={32} /></button>
    <button class="danger" onclick={api.stop} aria-label={t('stop')} title={t('stop')}><Icon name="stop" size={32} /></button>
    <button onclick={api.next} aria-label={t('next')} title={t('next')}><Icon name="next" size={32} /></button>
    <button class={{ on: data.repeat }} aria-pressed={data.repeat} onclick={() => api.setRepeat(!data.repeat)}
      aria-label={t('repeat')} title={t('repeat')}><Icon name="repeat" size={32} /></button>
  </div>
</section>

{#if images?.available}
  <section class="card">
    <h2>{t('images')}</h2>
    <button class="wide" onclick={api.hideImages}><Icon name="hideImage" size={24} /> {t('hideImages')}</button>
    <label class="check">
      <input type="checkbox" bind:this={showImagesBox} checked={images.enabled} onchange={(e) => setShowImages(e.currentTarget)} />
      <span>{t('showImages')}</span>
    </label>
    {#if imageScreens.length === 0}
      <p class="hint">{t('noSelectableScreen')}</p>
    {:else}
      <label class="field">
        <span>{t('imageScreen')}</span>
        <select value={screenValue} onchange={(e) => setImageScreen(e.currentTarget)}>
          {#if !images.screen}
            <option value="" disabled>{t('noImageScreen')}</option>
          {:else if chosenScreenMissing}
            <option value={images.screen}>{t('screenNotAttached')}</option>
          {/if}
          {#each imageScreens as s (s.id)}
            <option value={s.id}>{screenLabel(s.width, s.height, s.name)}</option>
          {/each}
        </select>
      </label>
    {/if}
  </section>
{/if}

<section class="card">
  <h2>{t('volume')}</h2>
  <VolumeSlider label={t('overall')} value={data.volume.overall} onchange={(v) => api.setVolume('overall', v)} />
  <VolumeSlider label={t('music')} value={data.volume.music} onchange={(v) => api.setVolume('music', v)} />
  <VolumeSlider label={t('sounds')} value={data.volume.sounds} onchange={(v) => api.setVolume('sounds', v)} />
</section>

<section class="card">
  <dl>
    <dt>{t('mode')}</dt>
    <dd>{data.activeMode ?? t('none')}</dd>
    <dt>{t('activeElements')}</dt>
    <dd>{activeTitles.length > 0 ? activeTitles.join(', ') : t('none')}</dd>
  </dl>
</section>
