(function () {
  'use strict';

  var STORAGE_PROGRESS = 'zono.progress';
  var STORAGE_THEME = 'zono.theme';

  function readProgress() {
    try {
      return JSON.parse(localStorage.getItem(STORAGE_PROGRESS) || '{}');
    } catch (e) {
      return {};
    }
  }

  function writeProgress(map) {
    try {
      localStorage.setItem(STORAGE_PROGRESS, JSON.stringify(map));
    } catch (e) {
      /* приватный режим: прогресс просто не сохранится */
    }
  }

  function currentFile() {
    var parts = window.location.pathname.split('/');
    return parts[parts.length - 1] || 'index.html';
  }

  /* ---------- тема ---------- */
  function applyTheme(theme) {
    document.documentElement.setAttribute('data-bs-theme', theme);
    var icon = document.getElementById('theme-icon');
    if (icon) {
      icon.className = theme === 'dark' ? 'bi bi-sun' : 'bi bi-moon-stars';
    }
    try {
      localStorage.setItem(STORAGE_THEME, theme);
    } catch (e) { /* ignore */ }
  }

  function initTheme() {
    var stored = null;
    try {
      stored = localStorage.getItem(STORAGE_THEME);
    } catch (e) { /* ignore */ }

    var preferred = stored || (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
    applyTheme(preferred);

    var toggle = document.getElementById('theme-toggle');
    if (toggle) {
      toggle.addEventListener('click', function () {
        var next = document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
        applyTheme(next);
      });
    }
  }

  /* ---------- боковая навигация ---------- */
  function buildNav() {
    var nav = document.getElementById('book-nav');
    if (!nav || !window.ZONO_TOC) {
      return;
    }

    var progress = readProgress();
    var active = currentFile();
    var html = '';

    window.ZONO_TOC.forEach(function (group) {
      html += '<li class="toc-part">' + group.part + '</li>';

      group.items.forEach(function (item) {
        var isActive = item.file === active;
        var isDone = !!progress['ch' + item.n];
        var classes = 'toc-chapter';

        if (isActive) {
          classes += ' active';
        }

        if (item.status === 'planned') {
          classes += ' planned';
        }

        if (isDone) {
          classes += ' done';
        }

        var label = '<span class="toc-num">' + (item.n === '0' ? '·' : item.n) + '</span><span>' + item.title + '</span>';

        if (item.status === 'planned') {
          html += '<li><span class="' + classes + '" title="Глава ещё не написана">' + label + '</span></li>';
        } else {
          var onIndex = active === 'index.html';
          var href;

          if (item.file === 'index.html') {
            href = onIndex ? 'index.html' : '../index.html';
          } else {
            href = onIndex ? 'chapters/' + item.file : item.file;
          }

          html += '<li><a class="' + classes + '" href="' + href + '">' + label + '</a></li>';
        }
      });
    });

    nav.innerHTML = html;
  }

  /* ---------- прогресс главы ---------- */
  function initChapterProgress() {
    var chapter = document.body.getAttribute('data-chapter');
    if (!chapter) {
      return;
    }

    var progress = readProgress();
    var button = document.getElementById('mark-chapter');
    var bar = document.getElementById('chapter-bar');

    function render() {
      var done = !!progress[chapter];

      if (button) {
        button.classList.toggle('btn-success', done);
        button.classList.toggle('btn-outline-success', !done);
        button.innerHTML = done
          ? '<i class="bi bi-check2-circle me-1"></i>Глава пройдена'
          : '<i class="bi bi-circle me-1"></i>Отметить главу пройденной';
      }

      if (bar) {
        bar.style.width = done ? '100%' : '8%';
      }
    }

    if (button) {
      button.addEventListener('click', function () {
        progress[chapter] = !progress[chapter];
        writeProgress(progress);
        render();
        buildNav();
      });
    }

    render();
  }

  /* ---------- содержание главы ---------- */
  function buildChapterToc() {
    var holder = document.getElementById('chapter-toc');
    var article = document.getElementById('chapter-body');

    if (!holder || !article) {
      return;
    }

    var headings = article.querySelectorAll('h2[id]');
    if (!headings.length) {
      var box = holder.closest('.chapter-inline-toc');
      if (box) {
        box.remove();
      }
      return;
    }

    var html = '<ol class="mb-0">';

    headings.forEach(function (h) {
      html += '<li><a href="#' + h.id + '">' + h.textContent.trim() + '</a></li>';

      var link = document.createElement('a');
      link.className = 'anchor-link';
      link.href = '#' + h.id;
      link.textContent = '§';
      h.appendChild(link);
    });

    holder.innerHTML = html + '</ol>';
  }

  /* ---------- кнопки копирования ---------- */
  function initCopyButtons() {
    document.querySelectorAll('.code-wrap').forEach(function (wrap) {
      var pre = wrap.querySelector('pre');
      if (!pre) {
        return;
      }

      var button = document.createElement('button');
      button.type = 'button';
      button.className = 'copy-btn';
      button.textContent = 'copy';

      button.addEventListener('click', function () {
        var text = pre.innerText;
        var done = function () {
          button.textContent = 'copied';
          setTimeout(function () { button.textContent = 'copy'; }, 1500);
        };

        if (navigator.clipboard && navigator.clipboard.writeText) {
          navigator.clipboard.writeText(text).then(done, done);
        } else {
          var area = document.createElement('textarea');
          area.value = text;
          document.body.appendChild(area);
          area.select();
          document.execCommand('copy');
          document.body.removeChild(area);
          done();
        }
      });

      wrap.appendChild(button);
    });
  }

  /* ---------- подсветка синтаксиса ---------- */
  function initHighlight() {
    if (!window.hljs) {
      return;
    }

    document.querySelectorAll('pre.code code').forEach(function (block) {
      if (block.querySelector('.hljs')) {
        return;
      }

      try {
        hljs.highlightElement(block);
      } catch (e) { /* оставляем как есть */ }
    });
  }

  /* ---------- мобильное меню ---------- */
  function initNavToggle() {
    var toggle = document.getElementById('nav-toggle');
    if (!toggle) {
      return;
    }

    toggle.addEventListener('click', function () {
      document.body.classList.toggle('nav-open');
    });

    document.querySelectorAll('#book-nav a').forEach(function (link) {
      link.addEventListener('click', function () {
        document.body.classList.remove('nav-open');
      });
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    initTheme();
    buildNav();
    initChapterProgress();
    buildChapterToc();
    initCopyButtons();
    initHighlight();
    initNavToggle();
  });
})();

