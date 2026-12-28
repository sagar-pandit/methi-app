import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CityBox } from './city-box';

const mumbai = { id: 'c1', name: 'Mumbai' };
const pune = { id: 'c2', name: 'Pune' };

describe('CityBox', () => {
  let fixture: ComponentFixture<CityBox>;
  let box: HTMLInputElement;
  let chosen: string[];

  beforeEach(() => {
    fixture = TestBed.createComponent(CityBox);
    fixture.componentRef.setInput('cities', [mumbai, pune]);
    chosen = [];
    fixture.componentInstance.chosen.subscribe((id) => chosen.push(id));
    box = (fixture.nativeElement as HTMLElement).querySelector('input')!;
  });

  async function show(city?: typeof pune) {
    fixture.componentRef.setInput('city', city);
    await fixture.whenStable();
  }

  async function open() {
    box.focus();
    box.click();
    await settle();
  }

  async function type(text: string) {
    box.value = text;
    box.dispatchEvent(new Event('input', { bubbles: true }));
    await settle();
  }

  async function press(key: string, keyCode: number) {
    box.dispatchEvent(new KeyboardEvent('keydown', { key, keyCode, bubbles: true } as object));
    await settle();
  }

  // Material updates its list a moment later.
  async function settle() {
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }

  const options = () => Array.from(document.querySelectorAll<HTMLElement>('mat-option'));
  const names = () => options().map((option) => option.textContent?.trim());

  it('asks for a city when there is none', async () => {
    await show();

    expect(box.value).toBe('');
    expect(box.placeholder).toBe('Choose a city');
  });

  it('shows the city selected, and every city, when the list opens', async () => {
    await show(pune);
    await open();

    expect(box.value).toBe('Pune');
    expect(box.value.slice(box.selectionStart!, box.selectionEnd!)).toBe('Pune');
    expect(names()).toEqual(['Mumbai', 'Pune']);
  });

  it('replaces the name with the first letter typed, and keeps that letter when the list opens again', async () => {
    await show(pune);
    await open();
    await press('Escape', 27);
    box.setSelectionRange(4, 4);

    box.dispatchEvent(new KeyboardEvent('keydown', { key: 'm', bubbles: true }));
    expect([box.selectionStart, box.selectionEnd]).toEqual([0, 4]);
    // What the browser does with the letter.
    box.setRangeText('m', 0, 4, 'end');
    box.dispatchEvent(new Event('input', { bubbles: true }));
    await settle();

    expect(names()).toEqual(['Mumbai']);
    expect([box.selectionStart, box.selectionEnd]).toEqual([1, 1]);
  });

  it('chooses nothing on Enter before anything is typed', async () => {
    await show(pune);
    await open();
    await press('Enter', 13);

    expect(chosen).toEqual([]);
  });

  it.each(['mum', ' MUM '])(
    'finds a city by typing "%s", and chooses it on Enter',
    async (text) => {
      await show(pune);
      await open();
      await type(text);
      expect(names()).toEqual(['Mumbai']);

      await press('Enter', 13);

      expect(chosen).toEqual([mumbai.id]);
    },
  );

  it('chooses the city that is clicked, and shows it once it is the chosen one', async () => {
    await show(pune);
    await open();

    options()[0].click();
    await settle();
    expect(chosen).toEqual([mumbai.id]);
    await show(mumbai);

    expect(box.value).toBe('Mumbai');
    expect(names()).toEqual([]);
  });

  it('says that no city matches, and keeps what was typed', async () => {
    await show(pune);
    await open();
    await type('zzz');

    expect(names()).toEqual(['No city matches']);
    expect(box.value).toBe('zzz');
    await press('Enter', 13);
    expect(chosen).toEqual([]);
  });

  it.each([
    ['Tab', 9],
    ['Escape', 27],
  ])('shows the chosen city again when the visitor leaves with %s', async (key, keyCode) => {
    await show(pune);
    await open();
    await type('zz');
    await press(key, keyCode);

    expect(box.value).toBe('Pune');
    expect(names()).toEqual([]);
    expect(chosen).toEqual([]);
  });

  it('cannot be used until the cities are loaded', async () => {
    fixture.componentRef.setInput('cities', []);
    await show();
    expect(box.disabled).toBe(true);

    fixture.componentRef.setInput('cities', [mumbai, pune]);
    await show();
    expect(box.disabled).toBe(false);
  });
});
