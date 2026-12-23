using CommunityToolkit.Mvvm.ComponentModel;

namespace PasswordManager.Infrastructure;

// Базовый класс модели представления: реализует уведомления об изменении
// свойств (INotifyPropertyChanged) через CommunityToolkit.Mvvm.
public abstract class ViewModelBase : ObservableObject
{
    private string _title = string.Empty;
    private string _description = string.Empty;

    // Заголовок экрана, отображаемый в шапке страницы.
    public string Title
    {
        get => _title;
        protected set => SetProperty(ref _title, value);
    }

    // Краткое описание назначения экрана.
    public string Description
    {
        get => _description;
        protected set => SetProperty(ref _description, value);
    }
}
