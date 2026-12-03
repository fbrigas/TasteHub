import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';

import { SuggestIngredient } from './suggest-ingredient';

describe('SuggestIngredient', () => {
  let component: SuggestIngredient;
  let fixture: ComponentFixture<SuggestIngredient>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SuggestIngredient],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(SuggestIngredient);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
