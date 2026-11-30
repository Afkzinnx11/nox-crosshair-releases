# Publicar atualizações da NOX Crosshair Pro

O canal oficial é https://github.com/Afkzinnx11/nox-crosshair-releases/releases/latest/download/nox-release.txt. Publique cada versão estável em GitHub Releases com o executável e o arquivo assinado nox-release.txt na mesma versão. Marque a publicação como a versão mais recente após anexar os arquivos.

Escolha um endereço HTTPS permanente para o arquivo `nox-release.txt`. O Discord pode distribuir o ZIP inicial. Mantenha o arquivo do canal e os executáveis das próximas versões em uma hospedagem HTTPS estável.

1. Suba a versão em `src/AppBranding.cs` e rode `build.ps1`. O nome do executável é `NOXCrosshairPro.exe`.
2. Publique o executável em um endereço HTTPS específico da versão.
3. Na conta Windows que criou a chave, gere o arquivo assinado com `tools/New-ReleaseManifest.ps1`. Passe o executável compilado em `-Executable`, a URL publicada em `-DownloadUrl` e o destino em `-ManifestPath`.
4. Publique o arquivo assinado no endereço permanente depois de verificar que o novo executável já está acessível.
5. Use esse endereço permanente como a única linha de `nox_update_url.txt` no ZIP inicial. Quem já extraiu um ZIP sem esse arquivo pode colar o endereço em **Sistema & Atalhos → Configurar canal**.

A chave privada está armazenada no perfil criptográfico da conta Windows que preparou a V3.1. A chave pública correspondente está em `assets/update-public.xml` e é incluída no executável. Use a mesma chave para assinar as próximas versões. O arquivo de versão assinado inclui o número da versão, o endereço HTTPS do executável e o SHA-256.
