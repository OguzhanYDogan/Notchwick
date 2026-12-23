# Yeni sürüm çıkarma

README'deki indirme bağlantısı her zaman yayımlanmış son sürümü gösterir. `main` dalındaki değişiklikler, yeni bir
sürüm yayımlanana kadar kullanıcılara ulaşmaz.

1. `src/Notchwick/Notchwick.csproj` içindeki `<Version>` değerini artırın (örneğin `1.1.0`) ve `main` dalına birleştirin.
2. Güncel `main` üzerinde aynı sürümle bir etiket gönderin:

   ```powershell
   git switch main
   git pull
   git tag v1.1.0
   git push origin v1.1.0
   ```

3. GitHub Actions testleri çalıştırır, kurulum dosyasını üretir ve taslak bir sürüm hazırlar. Etiket ile
   `<Version>` farklıysa ya da etiketlenen commit `main` dalında değilse durur.
4. [Sürümler sayfasında](https://github.com/OguzhanYDogan/Notchwick/releases) taslağı açın, kurulum dosyasını
   indirip deneyin, notlara neler değiştiğini yazın ve **Publish release** ile yayımlayın.

Etiket göndermeden denemek için **Actions → Release → Run workflow** kullanılabilir. Bu yalnızca kurulum dosyasını
üretir; dosya çalışmanın sayfasındaki **Artifacts** bölümünden indirilir.
