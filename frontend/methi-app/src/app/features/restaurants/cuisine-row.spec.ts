import { TestBed } from '@angular/core/testing';
import { CuisineRow } from './cuisine-row';

describe('CuisineRow', () => {
  async function show(scrollLeft: number) {
    const fixture = TestBed.createComponent(CuisineRow);
    fixture.componentRef.setInput('cuisines', ['Chinese', 'Italian']);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    // The test browser has no layout, so the sizes are made up.
    const row = element.querySelector('ul')!;
    row.scrollBy = vi.fn();
    Object.defineProperties(row, {
      scrollLeft: { value: scrollLeft },
      clientWidth: { value: 100 },
      scrollWidth: { value: 300 },
    });
    row.dispatchEvent(new Event('scroll'));
    await fixture.whenStable();
    return { element, row };
  }

  it.each([
    ['start', 0, false, true],
    ['middle', 100, true, true],
    ['end', 200, true, false],
  ])('at the %s, shows only the arrows that lead somewhere', async (_, left, before, after) => {
    const { element } = await show(left);

    expect(!!element.querySelector('.before')).toBe(before);
    expect(!!element.querySelector('.after')).toBe(after);
  });

  it('moves the row with the arrows', async () => {
    const { element, row } = await show(100);

    element.querySelector<HTMLElement>('.after')!.click();
    expect(row.scrollBy).toHaveBeenLastCalledWith({ left: 80, behavior: 'smooth' });
    element.querySelector<HTMLElement>('.before')!.click();
    expect(row.scrollBy).toHaveBeenLastCalledWith({ left: -80, behavior: 'smooth' });
  });
});
