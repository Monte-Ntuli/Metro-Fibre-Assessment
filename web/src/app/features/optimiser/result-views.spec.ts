import { TestBed } from '@angular/core/testing';
import { OptimiseResponse, TargetResponse } from '../../core/models/api.models';
import { ResultView } from './result-view';
import { TargetResultView } from './target-result-view';

const best = {
  dishes: [{ recipe: 'Pie', count: 1, peopleFed: 1 }],
  ingredients: [{ ingredient: 'Dough', available: 2, used: 2, leftover: 0, shortfall: 0 }],
};

const optimised: OptimiseResponse = {
  solver: 'exhaustive',
  tieBreak: 'fewest-dishes',
  isOptimal: true,
  peopleFed: 1,
  solveTimeMilliseconds: 0.2,
  nodesVisited: 4,
  bestPlan: best,
  optimalPlans: [{ counts: { Pie: 1 } }],
  bindingIngredients: [],
  extraUnitGains: [],
  explanation: 'x',
};

const targeted: TargetResponse = {
  targetPeople: 1,
  isExactMatch: true,
  peopleFed: 1,
  maxPeopleFed: 3,
  tieBreak: 'fewest-dishes',
  solveTimeMilliseconds: 0.2,
  nodesVisited: 4,
  bestPlan: best,
  otherPlans: [],
  explanation: 'x',
};

async function renderResult(result: OptimiseResponse) {
  const fixture = TestBed.createComponent(ResultView);
  fixture.componentRef.setInput('result', result);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

async function renderTarget(result: TargetResponse) {
  const fixture = TestBed.createComponent(TargetResultView);
  fixture.componentRef.setInput('result', result);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

describe('ResultView', () => {
  it('says "person" for one and "people" otherwise', async () => {
    expect((await renderResult(optimised)).querySelector('.total')?.textContent).toContain(
      'person',
    );
    expect(
      (await renderResult({ ...optimised, peopleFed: 5 })).querySelector('.total')?.textContent,
    ).toContain('people');
  });

  it.each([
    [0.2, '< 1 ms'],
    [4.26, '4.3 ms'],
    [42.4, '42 ms'],
  ])('shows a solve time of %s ms as "%s"', async (ms, shown) => {
    const element = await renderResult({ ...optimised, solveTimeMilliseconds: ms });

    expect(element.querySelector('.facts')?.textContent).toContain(shown);
  });

  it('leaves out "other plans" when there is only the recommended one', async () => {
    expect((await renderResult(optimised)).querySelector('.plans')).toBeNull();
  });
});

describe('TargetResultView', () => {
  it('says "person" for one and "people" otherwise', async () => {
    expect((await renderTarget(targeted)).querySelector('.total')?.textContent).toContain('person');
    expect(
      (await renderTarget({ ...targeted, peopleFed: 5 })).querySelector('.total')?.textContent,
    ).toContain('people');
  });

  it('says nothing needs cooking when no dish is made', async () => {
    const element = await renderTarget({
      ...targeted,
      targetPeople: 0,
      peopleFed: 0,
      bestPlan: { dishes: [{ recipe: 'Pie', count: 0, peopleFed: 0 }], ingredients: [] },
    });

    expect(element.textContent).toContain('Nothing needs to be cooked.');
    expect(element.querySelector('table')?.textContent).not.toContain('Pie');
  });

  it('flags a plan that is only the closest possible', async () => {
    const element = await renderTarget({ ...targeted, targetPeople: 9, isExactMatch: false });

    expect(element.querySelector('.badge')?.textContent).toContain('Closest possible to 9');
    expect(element.querySelector('.most')?.textContent).toContain('feed is 3');
  });
});
