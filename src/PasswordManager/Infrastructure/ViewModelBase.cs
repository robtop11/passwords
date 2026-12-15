using CommunityToolkit.Mvvm.ComponentModel;

namespace PasswordManager.Infrastructure;

/// <summary>
/// Базовый класс модели представления: реализует уведомления об изменении
/// свойств (INotifyPropertyChanged) через CommunityToolkit.Mvvm.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
    private string _title = string.Empty;
    private string _description = string.Empty;

    /// <summary>Заголовок экрана, отображаемый в шапке страницы.</summary>
    public string Title
    {
        get => _title;
        protected set => SetProperty(ref _title, value);
    }

    /// <summary>Краткое описание назначения экрана.</summary>
    public string Description
    {
        get => _description;
        protected set => SetProperty(ref _description, value);
    }
}
