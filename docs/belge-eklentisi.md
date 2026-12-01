# Claude belge eklentisi (D20)

AWL, kurulum sihirbazında resmi Marketplace kaynağını ekler ve belge eklentisini kullanıcı hesabına kurar. Böylece farklı çalışma klasörlerinde aynı kurulum kullanılabilir. Kurulumdan sonra listede kimlik, kullanıcı kapsamı ve etkinlik durumu denetlenir.

```powershell
claude plugin marketplace add anthropics/skills
claude plugin install document-skills@anthropic-agent-skills --scope user
claude plugin list --json
```

Claude Code yerel bir eklenti dizinini tek çalıştırma için `--plugin-dir` ile yüklemeyi de destekler. Bunun için önceden hazırlanmış yerel eklenti gerekir. AWL kullanıcı kurulumunu kullanır ve eklentinin dosyalarını yükleyiciye koymaz. [Claude Code eklentileri](https://code.claude.com/docs/en/plugins/overview) · [Kurulum kapsamları](https://code.claude.com/docs/en/plugins/install)

İncelenen resmi kaynak sürümü `e4bb5d960d87126ff3b3a8af1a104b7db67560ba`. Manifest PDF, DOCX, XLSX ve PPTX bileşenlerini listeler. Bu sürümde dördünün de LICENSE.txt içeriği Apache License 2.0 olup SHA256 özeti `58d1e17ffe5109a7ae296caafcadfdbe6a7d176f0bc4ab01e12a689b0499d8bd` değeridir. LIS-01 kapsamında AWL bu bileşenleri resmi kaynaktan kurar. [Sürüme sabitlenmiş kaynak ve lisans dosyaları](https://github.com/anthropics/skills/tree/e4bb5d960d87126ff3b3a8af1a104b7db67560ba/skills)

| İşlem | Bağımlılık ve doğrulama |
|---|---|
| DOCX metni | Python ile paragraf yazıldı, kaydedilen dosya açıldı ve metin karşılaştırıldı. Word belgesinin sayfa düzenini PDF'ye çizmek ayrıca bir dönüştürücü gerektirir. |
| XLSX hücresi | openpyxl ile hücre yazıldı, dosya yeniden açılıp değer doğrulandı. Formülün hesaplanmış sonucunu üretmek için eklentinin LibreOffice tabanlı yeniden hesaplama adımı gerekir. |
| PDF sayfaları | pypdf ile bir sayfalık dosya oluşturuldu ve yeniden açılarak sayfa sayısı doğrulandı. |
| PPTX üretimi | Eklentinin PptxGenJS yolu Node.js kullanır. AWL'nin temel Python paket listesi sunum üretimi içermez. |
| Biçimler arası dönüşüm | DOCX metnini Pandoc yoluyla dışa aktarmak pandoc, Office belgesini LibreOffice yoluyla çizmek soffice gerektirir. |

Üç Python denemesi, Linux üzerinde PATH harici komutlara kapalıyken örnek dosyalarla yürütüldü. Bunlar belge kitaplıklarının sonuçlarıdır. Gerçek Claude oturumu üzerinden seçim ve Windows kurulum akışı saha kabulünde ölçülecek. [Sürüme ait işlem tarifleri](https://github.com/anthropics/skills/tree/e4bb5d960d87126ff3b3a8af1a104b7db67560ba/skills)
