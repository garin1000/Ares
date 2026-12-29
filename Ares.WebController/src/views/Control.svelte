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
  // the chosen screen may be unplugged or show the Player's window now: it stays chosen
  const chosenScreenMissing = $derived(!!images?.screen && !imageScreens.some((s) => s.id === images.screen));

  function screenLabel(width: number, height: number, name: string): string {
    return `${name || t('imageScreen')} (${width} × ${height})`;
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
    <div class="transport">
      <button onclick={api.hideImages} aria-label={t('hideImages')} title={t('hideImages')}><Icon name="hideImage" size={32} /></button>
    </div>
    <label class="check">
      <input type="checkbox" checked={images.enabled} onchange={(e) => api.setImageDisplay(e.currentTarget.checked)} />
      <span>{t('showImages')}</span>
    </label>
    {#if imageScreens.length === 0 && !images.screen}
      <p class="hint">{t('noSelectableScreen')}</p>
    {:else}
      <label class="field">
        <span>{t('imageScreen')}</span>
        <select value={images.screen} onchange={(e) => api.setImageDisplay(images.enabled, e.currentTarget.value)}>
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
