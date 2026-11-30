## 改动 / What changes

<!-- 动机和改动范围。只与界面有关的改动请说明是否也需要同步到另一条版本线（main / winui/10.1）。 -->

## 验证 / Verification

- [ ] `dotnet build DiscImageStudio.slnx --configuration Release` 零错误零警告
- [ ] `dotnet run --project tests/DiscImageStudio.ArchitectureTests --configuration Release`
- [ ] 涉及 DVD 编码时：`dotnet run --project src/DvdImageSolver --configuration Release -- selftest`
- [ ] 涉及界面时：附截图；涉及刻录时：写明刻录机、盘片和结果
- [ ] 用户可见的改动已写入 `CHANGELOG.md`

## 关联 Issue / Related issues

<!-- Fixes #123 -->
