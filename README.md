# xivid
atmosfer eorzea dengan kearifan lokal. plugin dalamud ff14.

Plugin ini menampilkan teks FINAL FANTASY XIV dalam Bahasa Indonesia. Semua terjemahan masih berupa draf.

## Pasang

Kamu perlu menjalankan game lewat [XIVLauncher](https://goatcorp.github.io/) dengan Dalamud aktif.

1. Di dalam game, ketik `/xlsettings` lalu buka tab **Experimental**.
2. Di bagian **Custom Plugin Repositories**, tempel alamat ini di baris kosong, klik **+**, lalu simpan:

   ```
   https://github.com/klerikdust/xivid/releases/latest/download/repo.json
   ```

3. Ketik `/xlplugins`, cari **xivid**, lalu klik **Install**.
4. Ketik `/xivid` untuk memilih bagian teks mana yang diterjemahkan.

Versi baru muncul di `/xlplugins` seperti plugin lain.

## Rilis versi baru

Push sebuah tag, dengan nomor yang lebih tinggi dari rilis sebelumnya:

```
git tag v0.1.0
git push origin v0.1.0
```

GitHub Actions lalu membuat rilis berisi `latest.zip` dan `repo.json`. Kedua file itu juga bisa dibuat di komputer sendiri dengan `scripts/release.ps1 -Version 0.1.0`, lalu diunggah ke rilis dengan tag yang sama.

## Lisensi

AGPL-3.0-only. Mesin pengganti teksnya diadaptasi dari [FFXIV-Spanish-Patcher](https://github.com/JadeArkadian/FFXIV-Spanish-Patcher) karya Jade Arkadian dan para kontributornya.
