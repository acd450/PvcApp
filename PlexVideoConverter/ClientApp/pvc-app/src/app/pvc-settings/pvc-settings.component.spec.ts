import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { MatTooltipHarness } from '@angular/material/tooltip/testing';
import { of } from 'rxjs';

import { FfmpegSettings, PvcSettingsApiClient } from '../nswag/pvc-client';
import { PvcSettingsComponent } from './pvc-settings.component';

describe('PvcSettingsComponent', () => {
  let component: PvcSettingsComponent;
  let fixture: ComponentFixture<PvcSettingsComponent>;
  let api: jasmine.SpyObj<PvcSettingsApiClient>;

  beforeEach(async () => {
    api = jasmine.createSpyObj<PvcSettingsApiClient>(['settingsGET', 'settingsPOST']);
    api.settingsPOST.and.returnValue(of(undefined));
    await TestBed.configureTestingModule({
      imports: [PvcSettingsComponent]
    })
    .overrideComponent(PvcSettingsComponent, {
      set: { providers: [{ provide: PvcSettingsApiClient, useValue: api }] }
    })
    .compileComponents();
  });

  function loadSettings(settings: { videoSearchDepth?: number }) {
    api.settingsGET.and.returnValue(of(FfmpegSettings.fromJS(settings)));
    fixture = TestBed.createComponent(PvcSettingsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  it('updates the displayed depth as the slider moves and saves the selected value', () => {
    loadSettings({});
    const input: HTMLInputElement = fixture.nativeElement.querySelector('#video-search-depth');
    const readout: HTMLElement = fixture.nativeElement.querySelector('#video-search-depth-value');
    expect(input.type).toBe('range');
    expect(input.valueAsNumber).toBe(1);
    expect(readout.textContent?.trim()).toBe('1');

    for (const depth of [2, 3]) {
      input.valueAsNumber = depth;
      input.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      expect(readout.textContent?.trim()).toBe(String(depth));
    }

    expect(api.settingsPOST).not.toHaveBeenCalled();
    component.updateSettings();

    expect(api.settingsPOST).toHaveBeenCalledTimes(1);
    expect(api.settingsPOST.calls.mostRecent().args[0]?.toJSON().videoSearchDepth).toBe(3);
  });

  it('shows the configured depth on the slider and in the readout', () => {
    loadSettings({ videoSearchDepth: 2 });
    const input: HTMLInputElement = fixture.nativeElement.querySelector('#video-search-depth');
    const readout: HTMLElement = fixture.nativeElement.querySelector('#video-search-depth-value');

    expect([input.min, input.max, input.step]).toEqual(['1', '3', '1']);
    expect(input.valueAsNumber).toBe(2);
    expect(readout.textContent?.trim()).toBe('2');
  });

  it('explains the scope of the scan in the info tooltip', async () => {
    loadSettings({});
    const tooltip = await TestbedHarnessEnvironment.loader(fixture).getHarness(
      MatTooltipHarness.with({ selector: '[aria-label="About video search depth"]' })
    );

    await tooltip.show();
    expect(await tooltip.getTooltipText()).toContain('A depth of 1 includes immediate subfolders.');
  });
});
