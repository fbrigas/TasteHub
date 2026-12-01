import { Component, ElementRef, OnDestroy, OnInit, inject, viewChild } from '@angular/core';

@Component({
  selector: 'app-chef-cursor',
  standalone: true,
  template: `
    <div #hat class="chef-cursor" aria-hidden="true">
      <svg viewBox="0 0 32 32" xmlns="http://www.w3.org/2000/svg" fill="none">
        <path
          d="M9 22V15.5C5.7 15.2 4 12.9 4 10.2
             4 7.4 6.3 5.2 9.1 5.2
             10.2 5.2 11.2 5.5 12 6.1
             13.1 3.9 15.2 3 17.4 3.5
             19.3 3.9 20.6 5.2 21.1 6.9
             22 6.3 23.1 6 24.2 6.2
             26.5 6.5 28 8.4 28 10.7
             28 13.3 26.2 15.2 23 15.5V22"
          fill="#FFFFFF"
          stroke="#B96545"
          stroke-width="1.8"
          stroke-linejoin="round"
          stroke-linecap="round"
        />
        <path
          d="M9 21H23V27H9V21Z"
          fill="#FFF2E9"
          stroke="#B96545"
          stroke-width="1.8"
          stroke-linejoin="round"
        />
        <path d="M13 16V21M19 16V21" stroke="#D8A48B" stroke-width="1.2" stroke-linecap="round" />
      </svg>
    </div>
  `,
  styles: [
    `
      :host {
        display: block;
        pointer-events: none;
      }

      .chef-cursor {
        position: fixed;
        top: 0;
        left: 0;
        width: 24px;
        height: 24px;
        z-index: 9999;
        pointer-events: none;
        opacity: 0;
        will-change: transform, opacity;
        transition: opacity 0.25s ease;
        filter: drop-shadow(0 2px 2px rgba(0, 0, 0, 0.12));
      }

      .chef-cursor.visible {
        opacity: 1;
      }

      svg {
        display: block;
        width: 100%;
        height: 100%;
      }

      @media (pointer: coarse), (prefers-reduced-motion: reduce) {
        :host {
          display: none;
        }
      }
    `,
  ],
})
export class ChefCursor implements OnInit, OnDestroy {
  private readonly hat = viewChild.required<ElementRef<HTMLElement>>('hat');

  private readonly host = inject(ElementRef<HTMLElement>);

  private targetX = -100;
  private targetY = -100;
  private currentX = -100;
  private currentY = -100;

  private animationFrame = 0;
  private hideTimeout: ReturnType<typeof setTimeout> | null = null;
  private enabled = false;

  private readonly onMouseMove = (event: MouseEvent): void => {
    this.targetX = event.clientX + 14;
    this.targetY = event.clientY + 12;

    if (!this.enabled) {
      this.currentX = this.targetX;
      this.currentY = this.targetY;
      this.enabled = true;
    }

    this.hat().nativeElement.classList.add('visible');

    if (this.hideTimeout !== null) {
      clearTimeout(this.hideTimeout);
    }

    this.hideTimeout = setTimeout(() => {
      this.hat().nativeElement.classList.remove('visible');
    }, 900);
  };

  private readonly onMouseLeave = (): void => {
    this.hat().nativeElement.classList.remove('visible');
  };

  private readonly animate = (): void => {
    this.currentX += (this.targetX - this.currentX) * 0.16;
    this.currentY += (this.targetY - this.currentY) * 0.16;

    this.hat().nativeElement.style.transform = `translate3d(${this.currentX}px, ${this.currentY}px, 0)`;

    this.animationFrame = requestAnimationFrame(this.animate);
  };

  ngOnInit(): void {
    if (
      !window.matchMedia('(pointer: fine)').matches ||
      window.matchMedia('(prefers-reduced-motion: reduce)').matches
    ) {
      return;
    }

    document.addEventListener('mousemove', this.onMouseMove);
    document.addEventListener('mouseleave', this.onMouseLeave);

    this.animationFrame = requestAnimationFrame(this.animate);
  }

  ngOnDestroy(): void {
    document.removeEventListener('mousemove', this.onMouseMove);
    document.removeEventListener('mouseleave', this.onMouseLeave);

    cancelAnimationFrame(this.animationFrame);

    if (this.hideTimeout !== null) {
      clearTimeout(this.hideTimeout);
    }
  }
}
